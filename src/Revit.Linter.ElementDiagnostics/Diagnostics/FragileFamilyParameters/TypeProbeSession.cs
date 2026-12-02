using System.Diagnostics;
using System.Globalization;
using Microsoft.Extensions.Logging;
using Revit.Linter.Core.Abstractions.Models;

namespace Revit.Linter.ElementDiagnostics.Diagnostics.FragileFamilyParameters;

// What one probe of one value returned: whether the value broke the family, the text of the failure
// Revit raised, how many times the failure preprocessor ran, and whether Revit refused the parameter
// itself rather than the value.
internal readonly record struct ProbeOutcome(bool Broke, string Message, int PreprocessorCalls, bool Unsupported);

// Keeps one transaction group open for a family type: the current type is set once, every probe
// commits its own transaction so Revit validates the value, and the group rollback restores the
// type and every value at the end. The rollback itself costs nothing, while setting the type in
// every probe costs about a tenth of a second.
internal sealed class TypeProbeSession : IDisposable
{
    private readonly ILogger _logger;
    private readonly Document _document;
    private readonly FamilyManager _manager;
    private readonly FamilyType _type;
    private readonly TransactionGroup _group;

    public TypeProbeSession(
        Document document,
        FamilyManager manager,
        FamilyType type,
        ILogger logger)
    {
        _logger = logger;
        _document = document;
        _manager = manager;
        _type = type;
        _group = new TransactionGroup(document, DiagnosticProbeTransaction.Name);
        _group.Start();
        try
        {
            SetCurrentType();
        }
        catch (Exception)
        {
            _group.RollBack();
            _group.Dispose();
            throw;
        }
    }

    public long SwitchTicks { get; private set; }

    // Another group inside the type group: the probes of one parameter are rolled back as a whole
    // before the next parameter starts, so every parameter is probed from the values the family type
    // really has. Without it the last tested value of one parameter would stay in the type and could
    // change how the next parameter behaves.
    public ParameterProbeScope BeginParameterProbes() => new(_document);

    public ProbeOutcome Probe(FamilyParameter parameter, double value, bool isWholeNumber)
    {
        FailureCollector collector = new();
        using Transaction transaction = new(_document, DiagnosticProbeTransaction.Name);
        FailureHandlingOptions options = transaction.GetFailureHandlingOptions();
        options.SetFailuresPreprocessor(collector);
        // The failures of a probe are expected: the change is validated and reverted on purpose,
        // and the user must not see a dialog in the middle of a run.
        options.SetClearAfterRollback(true);
        transaction.SetFailureHandlingOptions(options);

        if (transaction.Start() != TransactionStatus.Started)
            throw new InvalidOperationException("The probe transaction did not start.");

        string? rejected = null;
        bool unsupported = false;
        try
        {
            // An integer parameter cannot hold a fraction, and Revit rejects the value instead of
            // rounding it, so a whole-number domain writes a whole number.
            if (isWholeNumber)
                _manager.Set(parameter, (int)value);
            else
                _manager.Set(parameter, value);
        }
        catch (Autodesk.Revit.Exceptions.ArgumentOutOfRangeException exception)
        {
            // The value is out of the parameter range: a rejection like a geometry error.
            rejected = exception.Message;
        }
        catch (Autodesk.Revit.Exceptions.ArgumentException)
        {
            // Revit declares the parameter itself invalid for this document, not the value.
            unsupported = true;
        }
        catch (Autodesk.Revit.Exceptions.InvalidOperationException)
        {
            // A parameter that cannot be changed, for example a formula parameter.
            unsupported = true;
        }
        catch (Autodesk.Revit.Exceptions.ApplicationException exception)
        {
            // Any other refusal of the value is a break, like a geometry error.
            rejected = exception.Message;
        }

        if (unsupported)
        {
            // The using above rolls the transaction back, so nothing stays open.
            return new(false, string.Empty, 0, Unsupported: true);
        }

        // Revit validates a change and rebuilds the geometry only when the transaction ends. A
        // rollback would discard the change before that check, which is why the probe commits
        // and the transaction group reverts the commit.
        TransactionStatus status = transaction.Commit(options);
        bool broke = rejected is not null || collector.HasErrors;
        string message = rejected ?? collector.Message;

        _logger.LogDebug(
            "SHRD0043 probe {TypeName}.{ParameterName} = {ProbeValue}: commit {CommitStatus}, " +
            "preprocessor calls {PreprocessorCalls}, errors {ErrorCount} ({Errors}), warnings {WarningCount}, " +
            "rejected {Rejected}, broke {Broke}, document modified {IsModified}",
            _type.Name, FamilyParameterText.ReadName(parameter), FormatProbeValue(value), status,
            collector.InvocationCount, collector.Errors.Count, collector.Message, collector.WarningCount,
            rejected ?? string.Empty, broke, _document.IsModified);

        return new(broke, message, collector.InvocationCount, Unsupported: false);
    }

    public void Dispose()
    {
        try
        {
            if (_group.GetStatus() == TransactionStatus.Started)
                _group.RollBack();
        }
        finally
        {
            _group.Dispose();
        }
    }

    private void SetCurrentType()
    {
        if (_manager.CurrentType is { } currentType
            && string.Equals(currentType.Name, _type.Name, StringComparison.Ordinal))
            return;

        long started = Stopwatch.GetTimestamp();
        using Transaction transaction = new(_document, DiagnosticProbeTransaction.Name);
        transaction.Start();
        _manager.CurrentType = _type;
        transaction.Commit();
        SwitchTicks = Stopwatch.GetTimestamp() - started;
    }

    // The probe log shows the tested number in internal units without a symbol.
    private static string FormatProbeValue(double value) =>
        value.ToString("0.###", CultureInfo.CurrentCulture);
}

// Rolls back every probe of one parameter when it ends: the family type keeps the values it had
// before the parameter was probed.
internal sealed class ParameterProbeScope : IDisposable
{
    private readonly TransactionGroup _group;

    public ParameterProbeScope(Document document)
    {
        _group = new TransactionGroup(document, DiagnosticProbeTransaction.Name);
        try
        {
            _group.Start();
        }
        catch (Exception)
        {
            _group.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        try
        {
            if (_group.GetStatus() == TransactionStatus.Started)
                _group.RollBack();
        }
        finally
        {
            _group.Dispose();
        }
    }
}
