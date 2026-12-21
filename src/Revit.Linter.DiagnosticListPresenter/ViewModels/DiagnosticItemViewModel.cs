using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Revit.Linter.ConfigurationPath.Abstractions.Models;
using Revit.Linter.ConfigurationPath.Abstractions.Services;
using Revit.Linter.Core.Abstractions.Services;
using Revit.Linter.DialogPresenter.Abstractions;
using Revit.Linter.Localization;
using Revit.Linter.Presentation.Models;
using Revit.Linter.Presentation.Services;
using Revit.Linter.ReportMessaging;
using System.Globalization;
using Revit.Linter.DiagnosticListPresenter.Interactions.Abstractions.Services;

namespace Revit.Linter.DiagnosticListPresenter.ViewModels;

internal sealed partial class DiagnosticItemViewModel(
    IUserInterfaceActivityStream activityStream,
    IDiagnosticConfigurationWriter configurationWriter,
    IShellLauncher shellLauncher,
    IConfirmationDialog confirmationDialog,
    IDialog dialog,
    INewDiagnosticOffer newDiagnosticOffer,
    ILogger<DiagnosticItemViewModel> logger) : ObservableObject
{
    private const string ResourceBaseName =
        "Revit.Linter.Localization.DiagnosticListPresenter.ViewModels.DiagnosticListViewModel";

    private DiagnosticState? _state;
    private DiagnosticRuleType? _ruleType;

    public string Code { get; private set; } = string.Empty;

    /// <summary>Gets the key that orders the row by its diagnostic code.</summary>
    public DiagnosticCodeSortKey CodeSortKey => new(Code);

    public string Description { get; private set; } = string.Empty;

    /// <summary>Gets the description parts, where a <c>[text](url)</c> link is a hyperlink.</summary>
    public IReadOnlyList<ReportTextPart> DescriptionParts { get; private set; } = [];

    public bool IsObsolete { get; private set; }
    public bool IsTour { get; private set; }
    public bool IsDebug { get; private set; }
    public string? ConfigurationPath { get; private set; }
    public bool HasConfiguration => ConfigurationPath is not null;

    /// <summary>Gets whether the row can return its check to the values that ship with the product.</summary>
    /// <remarks>A built-in check has no configuration rule of its own, so its rule type is <see langword="null"/>.</remarks>
    public bool CanResetToDefaults => _ruleType is null;

    /// <summary>Gets whether the diagnostic appeared after the user's last start and the user has not answered it.</summary>
    public bool IsNew { get; private set; }

    /// <summary>Gets whether the diagnostic is still in preview.</summary>
    public bool IsPreview { get; private set; }

    /// <summary>Gets whether the row can delete the rule that declares its check.</summary>
    /// <remarks>The managed practical-tour rule is installed and removed by the tour, so it is not deletable.</remarks>
    public bool CanDelete => _ruleType is { } ruleType
        && ruleType != DiagnosticRuleType.BuiltIn
        && !IsTour
        && HasConfiguration;

    /// <summary>Gets whether the configuration menu shows any check-level action.</summary>
    public bool HasRowActions => CanResetToDefaults || CanDelete;

    public Action? OpenDocumentationDelegate { get; private set; }

    /// <summary>Gets the callback that tells the owning list which row changed its enabled state.</summary>
    /// <remarks>
    /// The row does not publish the selection activity itself: only the owning list knows every enabled
    /// diagnostic, so the list publishes one activity with the complete enabled set after each change.
    /// </remarks>
    public Action<DiagnosticItemViewModel>? SelectionChangedDelegate { get; private set; }

    /// <summary>Gets the callback that tells the owning list that the row changed the configuration files.</summary>
    public Action? ConfigurationChangedDelegate { get; private set; }

    public string ObsoleteDescription { get; private set; } = string.Empty;
    public TargetType TargetType { get; private set; }
    public IReadOnlyList<string> Tags { get; private set; } = DiagnosticTags.None;
    /// <summary>Gets the tags as one text, used to sort the column.</summary>
    public string TagsText => string.Join(", ", Tags);
    public bool HasTags => Tags.Count > 0;

    /// <summary>Gets the duration of the last full run, or a dash while the diagnostic has not run yet.</summary>
    public string LastRunDurationText { get; private set; } = string.Empty;

    /// <summary>Gets the duration of the last full run in milliseconds, used to sort the column.</summary>
    public double LastRunDurationSortKey { get; private set; } = -1;

    // The XAML row menu binds to instance members, so these labels stay instance properties.
#pragma warning disable S2325 // Members can be made static
    /// <summary>Gets the menu label that opens the file with its associated application.</summary>
    public string OpenConfigurationText => LocalizationResourceReader.GetString(ResourceBaseName, "openConfiguration_text");

    /// <summary>Gets the menu label that shows the Windows "Open with" dialog.</summary>
    public string OpenConfigurationWithText => LocalizationResourceReader.GetString(ResourceBaseName, "openConfigurationWith_text");

    /// <summary>Gets the menu label that opens the file in Notepad.</summary>
    public string OpenConfigurationInNotepadText => LocalizationResourceReader.GetString(ResourceBaseName, "openConfigurationInNotepad_text");

    /// <summary>Gets the menu label that shows the file selected in File Explorer.</summary>
    public string RevealConfigurationInExplorerText => LocalizationResourceReader.GetString(ResourceBaseName, "revealConfigurationInExplorer_text");

    /// <summary>Gets the menu label that returns the check to the values that ship with the product.</summary>
    public string ResetToDefaultsText => LocalizationResourceReader.GetString(ResourceBaseName, "resetToDefaults_text");

    /// <summary>Gets the menu label that deletes the rule that declares the check.</summary>
    public string DeleteDiagnosticText => LocalizationResourceReader.GetString(ResourceBaseName, "deleteDiagnostic_text");

    /// <summary>Gets the explanation of the dot that marks a diagnostic the user has not seen before.</summary>
    public string NewBadgeDescription => LocalizationResourceReader.GetString(ResourceBaseName, "newBadge_description");

    /// <summary>Gets the explanation of the flask that marks a diagnostic still in preview.</summary>
    public string PreviewBadgeDescription => LocalizationResourceReader.GetString(ResourceBaseName, "previewBadge_description");
#pragma warning restore S2325 // Members can be made static

    public bool IsActive
    {
        get => _state?.IsActive ?? false;
        set
        {
            if (_state is null || value == _state.IsActive) return;
            WriteState(isActive: value);
        }
    }

    public DiagnosticSeverity Severity
    {
        get => _state?.Severity ?? default;
        set
        {
            if (_state is null || value == _state.Severity) return;
            WriteState(severity: value);
        }
    }

    public void Initialize(
        ElementDiagnosticRegistration registration,
        Action? openDocumentation = null,
        Action<DiagnosticItemViewModel>? selectionChanged = null,
        Action? configurationChanged = null,
        bool isNew = false)
    {
        TargetType = TargetType.Element;
        Initialize(registration.Identity, registration.State, registration.RuleType,
            registration.ConfigurationPath, openDocumentation, selectionChanged, configurationChanged, isNew);
    }

    public void Initialize(
        DocumentDiagnosticRegistration registration,
        Action? openDocumentation = null,
        Action<DiagnosticItemViewModel>? selectionChanged = null,
        Action? configurationChanged = null,
        bool isNew = false)
    {
        TargetType = TargetType.Document;
        Initialize(registration.Identity, registration.State, registration.RuleType,
            registration.ConfigurationPath, openDocumentation, selectionChanged, configurationChanged, isNew);
    }

    #region [OpenConfiguration] Command - Open configuration

    [RelayCommand(CanExecute = nameof(HasConfiguration))]
    private void OpenConfiguration() =>
        LaunchConfiguration(static (launcher, path) => launcher.Open(path), publishOpenedActivity: true);

    #endregion

    #region [OpenConfigurationWith] Command - Open configuration with

    [RelayCommand(CanExecute = nameof(HasConfiguration))]
    private void OpenConfigurationWith() =>
        LaunchConfiguration(static (launcher, path) => launcher.OpenWith(path), publishOpenedActivity: true);

    #endregion

    #region [OpenConfigurationInNotepad] Command - Open configuration in Notepad

    [RelayCommand(CanExecute = nameof(HasConfiguration))]
    private void OpenConfigurationInNotepad() =>
        LaunchConfiguration(static (launcher, path) => launcher.OpenInNotepad(path), publishOpenedActivity: true);

    #endregion

    #region [RevealConfigurationInExplorer] Command - Reveal configuration in Explorer

    [RelayCommand(CanExecute = nameof(HasConfiguration))]
    private void RevealConfigurationInExplorer() =>
        LaunchConfiguration(static (launcher, path) => launcher.RevealInExplorer(path), publishOpenedActivity: false);

    #endregion

    #region [ResetToDefaults] Command - Reset to defaults

    /// <summary>Removes the built-in override of this diagnostic and restores the values from the product.</summary>
    [RelayCommand]
    private async Task ResetToDefaults(CancellationToken cancellationToken)
    {
        try
        {
            configurationWriter.ResetBuiltInOverride(Code);
            ConfigurationChangedDelegate?.Invoke();
            logger.LogInformation("Diagnostic {DiagnosticCode} was reset to its default values", Code);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to reset diagnostic {DiagnosticCode} to its default values", Code);
            await dialog.Show(
                new DialogRequest(FormatMessage("resetDiagnosticFailed_message", exception.Message)),
                cancellationToken);
        }
    }

    #endregion

    #region [DeleteDiagnostic] Command - Delete diagnostic

    /// <summary>Deletes the configuration rule that declares this diagnostic.</summary>
    [RelayCommand]
    private async Task DeleteDiagnostic(CancellationToken cancellationToken)
    {
        if (IsTour || _ruleType is not { } ruleType
            || ruleType == DiagnosticRuleType.BuiltIn
            || ConfigurationPath is not { Length: > 0 } path)
            return;

        bool confirmed = await confirmationDialog.Show(
            new ConfirmationDialogRequest(
                FormatMessage("deleteConfirm_message", Code), DeleteDiagnosticText),
            cancellationToken);
        if (!confirmed) return;

        try
        {
            configurationWriter.DeleteRule(path, Code, ruleType);
            ConfigurationChangedDelegate?.Invoke();
            logger.LogInformation(
                "Diagnostic {DiagnosticCode} was deleted from {ConfigurationPath}", Code, path);
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception, "Failed to delete diagnostic {DiagnosticCode} from {ConfigurationPath}", Code, path);
            await dialog.Show(
                new DialogRequest(FormatMessage("deleteFailed_message", exception.Message)),
                cancellationToken);
        }
    }

    #endregion

    #region [OpenDocumentation] Command - Open documentation

    /// <summary>Opens the documentation page of the module that registered this diagnostic.</summary>
    [RelayCommand]
    private void OpenDocumentation() => OpenDocumentationDelegate?.Invoke();

    #endregion

    #region [OpenDescriptionLink] Command - Open description link

    /// <summary>Opens the help page a diagnostic description links to.</summary>
    /// <param name="url">The address written in the description.</param>
    [RelayCommand]
    private void OpenDescriptionLink(string? url)
    {
        if (url is null || !DiagnosticDescriptionParser.IsWebAddress(url)) return;
        shellLauncher.OpenUrl(url);
    }

    #endregion

    private void LaunchConfiguration(
        Func<IShellLauncher, string, bool> launch,
        bool publishOpenedActivity)
    {
        if (ConfigurationPath is not { Length: > 0 } path) return;
        if (!launch(shellLauncher, path)) return;
        // Showing the file in Explorer is not opening it, so the tour does not see it as opening the rule.
        if (publishOpenedActivity)
            activityStream.Publish(new RuleConfigurationOpenedActivity(Code));
    }

    private void Initialize(
        IDiagnosticIdentity identity,
        DiagnosticState state,
        DiagnosticRuleType? ruleType,
        string? configurationPath,
        Action? openDocumentation,
        Action<DiagnosticItemViewModel>? selectionChanged,
        Action? configurationChanged,
        bool isNew)
    {
        _state = state;
        _ruleType = ruleType;
        Code = identity.Code;
        DescriptionParts = DiagnosticDescriptionParser.Parse(identity.Description);
        Description = ReportMessageParser.BuildPlainText(DescriptionParts);
        IsObsolete = identity.IsObsolete;
        IsTour = identity.SystemTags.Contains(DiagnosticTags.Tour);
        IsDebug = identity.SystemTags.Contains(DiagnosticTags.Debug);
        IsPreview = identity.IsPreview;
        ObsoleteDescription = identity.ObsoleteDescription;
        Tags = identity.Tags;
        ConfigurationPath = configurationPath;
        OpenDocumentationDelegate = openDocumentation;
        SelectionChangedDelegate = selectionChanged;
        ConfigurationChangedDelegate = configurationChanged;
        IsNew = isNew;
        ApplyRunDuration(duration: null);
    }

    /// <summary>Marks the row as a diagnostic the user has not seen before, or clears the mark.</summary>
    /// <param name="isNew">Whether the row is still offered to the user.</param>
    public void SetIsNew(bool isNew)
    {
        if (IsNew == isNew) return;
        IsNew = isNew;
        OnPropertyChanged(nameof(IsNew));
    }

    /// <summary>Applies the duration of the last full run, or clears it when the diagnostic has not run.</summary>
    /// <param name="duration">The recorded duration, or <see langword="null"/> when there is none.</param>
    public void ApplyRunDuration(TimeSpan? duration)
    {
        LastRunDurationText = duration is { } value
            ? FormatRunDuration(value)
            : LocalizationResourceReader.GetString(ResourceBaseName, "lastRunNever_text");
        LastRunDurationSortKey = duration?.TotalMilliseconds ?? -1;
        OnPropertyChanged(nameof(LastRunDurationText));
        OnPropertyChanged(nameof(LastRunDurationSortKey));
    }

    private static string FormatRunDuration(TimeSpan duration)
    {
        double milliseconds = duration.TotalMilliseconds;
        string format = LocalizationResourceReader.GetString(
            ResourceBaseName,
            milliseconds < 1000 ? "lastRunMilliseconds_text" : "lastRunSeconds_text");
        return string.Format(
            CultureInfo.CurrentCulture,
            format,
            milliseconds < 1000 ? milliseconds : duration.TotalSeconds);
    }

    private static string FormatMessage(string key, params object[] arguments) =>
        string.Format(
            CultureInfo.CurrentCulture,
            LocalizationResourceReader.GetString(ResourceBaseName, key),
            arguments);

    /// <summary>Creates the state change a bulk command persists for this row.</summary>
    /// <param name="isActive">The execution state the row must receive.</param>
    /// <returns>The change to persist, or <see langword="null"/> when the row has no configuration to write to.</returns>
    public DiagnosticRuleStateUpdate? CreateStateUpdate(bool isActive)
        => _state is null || ConfigurationPath is null
            ? null
            : new DiagnosticRuleStateUpdate(
                Code, _ruleType ?? DiagnosticRuleType.BuiltIn, isActive, _state.Severity, _state.IsHidden);

    /// <summary>Applies a state a bulk write has already persisted, without writing the configuration again.</summary>
    /// <param name="isActive">The persisted execution state.</param>
    /// <param name="severity">The persisted severity.</param>
    public void ApplyPersistedState(bool isActive, DiagnosticSeverity severity)
    {
        if (_state is null) return;

        if (_state.IsActive != isActive)
        {
            _state.IsActive = isActive;
            OnPropertyChanged(nameof(IsActive));
            SelectionChangedDelegate?.Invoke(this);
        }

        if (_state.Severity != severity)
        {
            _state.Severity = severity;
            OnPropertyChanged(nameof(Severity));
        }
    }

    private void WriteState(bool? isActive = null, DiagnosticSeverity? severity = null)
    {
        if (_state is null || ConfigurationPath is null) return;

        bool nextIsActive = isActive ?? _state.IsActive;
        DiagnosticSeverity nextSeverity = severity ?? _state.Severity;
        try
        {
            configurationWriter.UpdateState(
                ConfigurationPath,
                Code,
                _ruleType ?? DiagnosticRuleType.BuiltIn,
                nextIsActive,
                nextSeverity,
                _state.IsHidden);
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Failed to persist the state of diagnostic {DiagnosticCode} to {ConfigurationPath}",
                Code, ConfigurationPath);
            return;
        }

        ApplyPersistedState(nextIsActive, nextSeverity);

        // A new diagnostic the user changed in the list is answered: the offer stops counting it.
        if (isActive.HasValue && IsNew) newDiagnosticOffer.Acknowledge([Code]);
    }
}
