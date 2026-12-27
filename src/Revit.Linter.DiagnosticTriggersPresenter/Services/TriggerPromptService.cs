using Microsoft.Extensions.Logging;
using Revit.Context.Abstractions.Services;
using Revit.Linter.Behaviors;
using Revit.Linter.DiagnosticTriggers.Abstractions.Models;
using Revit.Linter.DiagnosticTriggers.Abstractions.Services;
using Revit.Linter.DiagnosticTriggersPresenter.ViewModels;
using Revit.Linter.DiagnosticTriggersPresenter.Views;
using Revit.Linter.ThemeManaging.Abstractions.Services;
using Revit.Linter.ThemeManaging.Resources;
using System.Globalization;
using System.Windows;
using System.Windows.Threading;

namespace Revit.Linter.DiagnosticTriggersPresenter.Services;

/// <summary>Shows the modeless and modal prompts that confirm a triggered diagnostic run.</summary>
internal sealed class TriggerPromptService(
    IThemeService themeService,
    IRevitUiContext revitContext,
    ILogger<TriggerPromptService> logger) : ITriggerPromptService
{
    public Task<TriggerPromptChoice> AskAsync(
        TriggerPromptRequest request, CancellationToken cancellationToken = default)
    {
        TaskCompletionSource<TriggerPromptChoice> completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        if (cancellationToken.IsCancellationRequested)
        {
            completion.TrySetResult(TriggerPromptChoice.Skip);
            return completion.Task;
        }

        bool isDarkTheme = themeService.IsDarkTheme;
        CultureInfo culture = CultureInfo.CurrentCulture;
        CultureInfo uiCulture = CultureInfo.CurrentUICulture;
        Thread thread = new(() => ShowModeless(request, isDarkTheme, culture, uiCulture, cancellationToken, completion))
        {
            IsBackground = true,
            Name = "Revit Linter trigger prompt",
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }

    public TriggerPromptChoice AskModal(TriggerPromptRequest request)
    {
        try
        {
            TriggerPromptViewModel viewModel = new(request);
            TriggerPromptView window = new() { DataContext = viewModel };
            ApplyTheme(window, themeService.IsDarkTheme);
            WindowOwner.Apply(window, revitContext.UIApplication?.MainWindowHandle ?? IntPtr.Zero);

            TriggerPromptChoice choice = TriggerPromptChoice.Skip;
            bool answered = false;
            viewModel.ChoiceSelected += selected =>
            {
                if (answered) return;
                answered = true;
                choice = selected;
                window.Close();
            };
            window.Closed += (_, _) =>
            {
                if (answered) return;
                answered = true;
                choice = TriggerPromptChoice.Skip;
            };
            window.ShowDialog();
            return choice;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to show the modal trigger prompt");
            return TriggerPromptChoice.Skip;
        }
    }

    private void ShowModeless(
        TriggerPromptRequest request,
        bool isDarkTheme,
        CultureInfo culture,
        CultureInfo uiCulture,
        CancellationToken cancellationToken,
        TaskCompletionSource<TriggerPromptChoice> completion)
    {
        try
        {
            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = uiCulture;
            Dispatcher dispatcher = Dispatcher.CurrentDispatcher;
            TriggerPromptViewModel viewModel = new(request);
            TriggerPromptView window = new() { DataContext = viewModel };
            ApplyTheme(window, isDarkTheme);

            bool answered = false;
            viewModel.ChoiceSelected += selected =>
            {
                if (answered) return;
                answered = true;
                completion.TrySetResult(selected);
                window.Close();
            };
            window.Closed += (_, _) =>
            {
                if (!answered)
                {
                    answered = true;
                    completion.TrySetResult(TriggerPromptChoice.Skip);
                }

                dispatcher.InvokeShutdown();
            };

            using CancellationTokenRegistration registration = cancellationToken.Register(() =>
            {
                try
                {
                    _ = dispatcher.BeginInvoke(() =>
                    {
                        completion.TrySetCanceled(cancellationToken);
                        window.Close();
                    });
                }
                catch (Exception)
                {
                    // The dispatcher already shut down while the window was closing.
                }
            });

            window.Topmost = true;
            window.ShowActivated = false;
            window.Show();
            Dispatcher.Run();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to show the trigger prompt");
            completion.TrySetResult(TriggerPromptChoice.Skip);
        }
    }

    private static void ApplyTheme(FrameworkElement root, bool isDarkTheme)
    {
        foreach (ResourceDictionary dictionary in root.Resources.MergedDictionaries)
        {
            if (dictionary is SharedThemeResources shared) shared.ApplyTheme(isDarkTheme);
        }
    }
}
