using Revit.Linter.DiagnosticTriggers.Abstractions.Models;

namespace Revit.Linter.DiagnosticTriggers.Abstractions.Services;

/// <summary>Asks the user to confirm a triggered diagnostic run.</summary>
public interface ITriggerPromptService
{
    /// <summary>Shows a modeless prompt and returns the user's answer.</summary>
    /// <param name="request">The prompt content.</param>
    /// <param name="cancellationToken">Cancels waiting for the answer.</param>
    /// <returns>The answer of the user.</returns>
    Task<TriggerPromptChoice> AskAsync(TriggerPromptRequest request, CancellationToken cancellationToken = default);

    /// <summary>Shows a prompt that blocks the caller until the user answers.</summary>
    /// <param name="request">The prompt content.</param>
    /// <returns>The answer of the user.</returns>
    /// <remarks>
    /// Used when closing a document must wait for the answer; the prompt offers no snooze in that case.
    /// </remarks>
    TriggerPromptChoice AskModal(TriggerPromptRequest request);
}
