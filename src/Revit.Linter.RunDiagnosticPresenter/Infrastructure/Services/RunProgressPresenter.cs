using Microsoft.Extensions.Logging;
using Revit.Context.Abstractions.Services;
using Revit.Linter.Diagnostic.Abstractions.Models;
using Revit.Linter.RunDiagnosticPresenter.Abstractions;
using Revit.Linter.RunDiagnosticPresenter.ViewModels;
using Revit.Linter.RunDiagnosticPresenter.Views;
using Revit.Linter.ThemeManaging.Abstractions.Services;
using Revit.Linter.ThemeManaging.Resources;
using System.Globalization;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Revit.Linter.RunDiagnosticPresenter.Infrastructure.Services;

/// <summary>Creates the progress window of one diagnostic run.</summary>
/// <remarks>
/// The window lives on its own user-interface thread. Revit runs every check on the thread that raises its idle
/// events, so a window on that thread would stop repainting and would not take the click on its stop button while
/// a slow check runs. The separate thread keeps the button clickable; the run then stops after the check that is
/// running, as the stop always does. The window is shown only when the run takes long enough to be worth it.
/// </remarks>
internal sealed class RunProgressPresenter(
        IThemeService themeService,
        IRevitContext revitContext,
        ILogger<RunProgressPresenter> logger)
    : IRunProgressPresenter
{
    /// <inheritdoc />
    public IRunProgress Begin(string documentTitle) => new RunProgress(
        documentTitle,
        themeService.IsDarkTheme,
        revitContext.UIApplication?.MainWindowHandle ?? IntPtr.Zero,
        CultureInfo.CurrentCulture,
        CultureInfo.CurrentUICulture,
        logger);

    private sealed class RunProgress : IRunProgress
    {
        private const int WindowWaitMilliseconds = 2000;

        private readonly string _documentTitle;
        private readonly bool _isDarkTheme;
        private readonly IntPtr _ownerHandle;
        private readonly CultureInfo _culture;
        private readonly CultureInfo _uiCulture;
        private readonly ILogger _logger;
        private readonly CancellationTokenSource _cancellation = new();
        private readonly ManualResetEventSlim _shown = new(false);
        private readonly ManualResetEventSlim _closed = new(false);
        private Dispatcher? _dispatcher;
        private RunProgressViewModel? _viewModel;
        private RunProgressView? _window;
        private DiagnosticRunProgress? _pendingProgress;
        private Exception? _failure;
        private Thread? _thread;
        private int _isShown;
        private bool _closeRequested;

        public RunProgress(
            string documentTitle,
            bool isDarkTheme,
            IntPtr ownerHandle,
            CultureInfo culture,
            CultureInfo uiCulture,
            ILogger logger)
        {
            _documentTitle = documentTitle;
            _isDarkTheme = isDarkTheme;
            _ownerHandle = ownerHandle;
            _culture = culture;
            _uiCulture = uiCulture;
            _logger = logger;
        }

        public bool IsVisible => Volatile.Read(ref _isShown) == 1;

        public CancellationToken CancellationToken => _cancellation.Token;

        public void Show()
        {
            if (_closeRequested || _thread is not null) return;

            _thread = new Thread(RunWindow)
            {
                IsBackground = true,
                Name = "Revit Linter progress",
            };
            _thread.SetApartmentState(ApartmentState.STA);
            _thread.Start();

            if (!_shown.Wait(WindowWaitMilliseconds, CancellationToken.None) || _failure is not null)
                _logger.LogError(
                    _failure, "The progress window of {DocumentTitle} did not open", _documentTitle);
        }

        public void Update(DiagnosticRunProgress progress)
        {
            Dispatcher? dispatcher = Volatile.Read(ref _dispatcher);
            if (dispatcher is null || dispatcher.HasShutdownStarted)
            {
                Interlocked.Exchange(ref _pendingProgress, progress);
                return;
            }

            try
            {
                _ = dispatcher.InvokeAsync(() => _viewModel?.Update(progress));
            }
            catch (Exception exception) when (exception is InvalidOperationException or TaskCanceledException)
            {
                // The window closed before the update arrived.
            }
        }

        public void Dispose()
        {
            if (_closeRequested) return;
            _closeRequested = true;

            Dispatcher? dispatcher = Volatile.Read(ref _dispatcher);
            if (dispatcher is not null && !dispatcher.HasShutdownStarted)
            {
                try
                {
                    _ = dispatcher.InvokeAsync(() =>
                    {
                        _window?.Close();
                        dispatcher.InvokeShutdown();
                    });
                }
                catch (Exception exception) when (exception is InvalidOperationException or TaskCanceledException)
                {
                    // The window closed before the run ended.
                }
            }

            _cancellation.Dispose();
            if (_thread is not null && _closed.Wait(WindowWaitMilliseconds, CancellationToken.None))
            {
                _shown.Dispose();
                _closed.Dispose();
            }
        }

        private void RunWindow()
        {
            try
            {
                Thread.CurrentThread.CurrentCulture = _culture;
                Thread.CurrentThread.CurrentUICulture = _uiCulture;
                _dispatcher = Dispatcher.CurrentDispatcher;
                _viewModel = new RunProgressViewModel(_documentTitle, RequestStop);

                RunProgressView window = new() { DataContext = _viewModel };
                ApplyTheme(window, _isDarkTheme);
                try
                {
                    if (_ownerHandle != IntPtr.Zero)
                    {
                        WindowInteropHelper owner = new(window);
                        owner.Owner = _ownerHandle;
                    }
                }
                catch (Exception exception)
                {
                    _logger.LogWarning(
                        exception,
                        "The progress window of {DocumentTitle} has no owner, so it stays on top",
                        _documentTitle);
                    window.Topmost = true;
                }

                window.Closed += (_, _) =>
                {
                    RequestStop();
                    Volatile.Write(ref _isShown, 0);
                    _dispatcher?.InvokeShutdown();
                };

                if (Interlocked.Exchange(ref _pendingProgress, null) is { } pending)
                    _viewModel.Update(pending);
                _window = window;
                window.Show();
                window.Activate();
                Volatile.Write(ref _isShown, 1);
                _shown.Set();
                _logger.LogInformation(
                    "Progress window of {DocumentTitle} opened (dark theme: {IsDarkTheme}, has owner: {HasOwner}, active: {IsActive})",
                    _documentTitle, _isDarkTheme, _ownerHandle != IntPtr.Zero, window.IsActive);
                Dispatcher.Run();
            }
            catch (Exception exception)
            {
                _failure = exception;
                _shown.Set();
            }
            finally
            {
                _closed.Set();
            }
        }

        private void RequestStop()
        {
            if (_closeRequested || _cancellation.IsCancellationRequested) return;
            _cancellation.Cancel();
        }

        private static void ApplyTheme(FrameworkElement root, bool isDarkTheme)
        {
            foreach (ResourceDictionary dictionary in root.Resources.MergedDictionaries)
            {
                if (dictionary is SharedThemeResources shared) shared.ApplyTheme(isDarkTheme);
            }
        }
    }
}
