using Autodesk.Revit.Attributes;
using Autodesk.Revit.UI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Revit.Async;
using Revit.Context.Abstractions.Services;
using Revit.Linter.DiagnosticTriggers.Abstractions.Services;
#if DEBUG
using Revit.Linter.DevDiagnostics.Services;
#endif
using Revit.Linter.DocumentQueries.Abstractions.Services;
using Revit.Linter.ElementContextMenu;
using Revit.Linter.ElementDependencyDefiners.Infrastructure;
using Revit.Linter.Infrastructure.ExternalApplications;
using Revit.Linter.Infrastructure.Services;
using Revit.Linter.Localization;
using Revit.Linter.Infrastructure.Utils;
using Revit.Linter.PreviewFeaturesPresenter.Interactions.Abstractions;
using Revit.Linter.PracticalTourPresenter.Interactions.Abstractions;
using Revit.Linter.TypeCatalogDiagnostics.Abstractions.Services;
using Revit.Linter.WelcomePresenter.Abstractions.Services;
using Revit.Linter.ConfigurationPath.Abstractions.Services;
using Revit.Linter.DiagnosticListPresenter.Interactions.Abstractions.Services;
using Revit.TransactionMemoryCache.Abstractions.Services;
using System.Reflection;
#if !AFTER2024
#endif

namespace Revit.Linter;

[Transaction(TransactionMode.Manual)]
[Regeneration(RegenerationOption.Manual)]
internal sealed partial class InitExternalApplication : ExternalApplication
{
    private static readonly string AssemblyPath = Assembly.GetExecutingAssembly().Location;
    private static IStringLocalizer<GlobalLocalizations> Localizer =>
        GetService<IStringLocalizer<GlobalLocalizations>>();
    private static ILogger<InitExternalApplication> Logger => GetService<ILogger<InitExternalApplication>>();

    private DiagnosticCatalogNotifier? _diagnosticCatalogNotifier;
    private ValueStoreNotifier? _valueStoreNotifier;
    private RevitApplicationEvents? _applicationEvents;
    private IDiagnosticTriggerRuntime? _diagnosticTriggers;
    private IPreviewFeaturesMode? _previewFeaturesMode;

    public override void OnStartup()
    {
        try
        {
            StartApplication();
        }
        catch (Exception exception)
        {
            LocalizationResourceReader.MissingKey -= LocalizationResourceReader_MissingKey;
            Serilog.Log.Fatal(exception, "Revit.Linter failed to start");
            Result = Autodesk.Revit.UI.Result.Failed;
            Program.Shutdown();
        }
    }

    private static void LocalizationResourceReader_MissingKey(
        object? sender,
        LocalizationMissingKeyEventArgs args) =>
        Serilog.Log.Warning(
            "Localization key '{LocalizationKey}' was not found in '{ResourceBaseName}' for culture '{Culture}'",
            args.Key,
            args.ResourceBaseName,
            args.Culture.Name);

    private void StartApplication()
    {
        LocalizationResourceReader.MissingKey += LocalizationResourceReader_MissingKey;
        RevitTask.Initialize(Application);
        GetService<RevitIdlingScheduler>().Initialize(Application);

        AssemblyLoadService.LoadAssemblies();

        InitializeRevitContext();
        InitializeRevitTransactionCache();

        // New built-in diagnostics start disabled for an existing user: the offer writes that choice before
        // the catalog and the panes read the configuration, so nothing new runs without the user's answer.
#if DEBUG
        // A Debug build removes what the previous start recorded about the development checks, so the offer of
        // those checks appears after every restart.
        try
        {
            GetService<DevDiagnosticOfferReset>().Reset();
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Failed to reset the offer state of the development checks");
        }
#endif
        try
        {
            GetService<INewDiagnosticOffer>().OfferNewDiagnostics();
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Failed to offer the new built-in diagnostics");
        }

        _diagnosticCatalogNotifier = GetService<DiagnosticCatalogNotifier>();
        _valueStoreNotifier = GetService<ValueStoreNotifier>();
        RegisterDockablePanes();
        HidePracticalTourPaneWithoutSession();

        string tabName = Localizer["ribbonTab_name"];
        try
        {
            Application.CreateRibbonTab(tabName);
        }
        catch (Exception exception)
        {
            // Revit throws when the tab already exists, which is expected after an add-in reload.
            Logger.LogDebug(exception, "The Revit Linter ribbon tab already exists");
        }

        AddRibbonButtons(Application, tabName);
        _previewFeaturesMode = GetService<IPreviewFeaturesMode>();
        _previewFeaturesMode.Changed += PreviewFeaturesMode_Changed;
        if (!_previewFeaturesMode.IsEnabled) HideTriggerPane();
        GetService<ElementContextMenuRegistration>().Register();

        GetService<ITypeCatalogChangesMonitor>().Run();

        // The event adapter owns every subscription: it takes the Revit objects from the context, so
        // the add-in host neither subscribes nor handles a Revit application event.
        _applicationEvents = GetService<RevitApplicationEvents>();
        _applicationEvents.Start();

        try
        {
            _diagnosticTriggers = GetService<IDiagnosticTriggerRuntime>();
            _diagnosticTriggers.Start();
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Failed to start the diagnostic triggers");
        }

        GetService<ITutorialSampleCopyService>().CleanupAbandonedCopies(GetService<IConfigurationPaths>().RevitVersion);

        Logger.LogInformation(
            "Revit.Linter {ProductVersion} started (Revit {RevitVersion})",
            typeof(InitExternalApplication).Assembly
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                ?? typeof(InitExternalApplication).Assembly.GetName().Version?.ToString()
                ?? "unknown",
            Application.ControlledApplication.VersionNumber);

        ScheduleWelcomeWizard();
        ScheduleUpdateNotification();
    }


    public override void OnShutdown()
    {
        ILogger? logger = null;
        try
        {
            logger = Logger;
            logger.LogInformation("Revit.Linter shutting down");

            GetService<ITypeCatalogChangesMonitor>().Stop();
            if (_previewFeaturesMode is not null)
                _previewFeaturesMode.Changed -= PreviewFeaturesMode_Changed;
            _previewFeaturesMode = null;
            _diagnosticCatalogNotifier?.Dispose();
            _diagnosticCatalogNotifier = null;
            _valueStoreNotifier?.Dispose();
            _valueStoreNotifier = null;

            _diagnosticTriggers?.Dispose();
            _diagnosticTriggers = null;

            _applicationEvents?.Dispose();
            _applicationEvents = null;

            GetService<RevitIdlingScheduler>().Dispose();
            RevitTask.Shutdown();
        }
        catch (Exception exception)
        {
            // The host may already be disposed after a failed startup; the static Serilog logger
            // still records the failure.
            if (logger is null)
                Serilog.Log.Error(exception, "Revit.Linter failed to shut down cleanly");
            else
                logger.LogError(exception, "Revit.Linter failed to shut down cleanly");
        }
        finally
        {
            LocalizationResourceReader.MissingKey -= LocalizationResourceReader_MissingKey;
            Program.Shutdown();
        }
    }


    private void InitializeRevitContext()
        => GetService<IRevitContextInitializer>().Initialize(Application);

    private static void InitializeRevitTransactionCache()
    {
        GetService<IRevitTransactionMemoryCacheInitializer>().Initialize();
        DocumentElementCollectorCache.Initialize(GetService<IDocumentQueryService>());
    }


    private static T GetService<T>() where T : notnull => Program.Provider.GetRequiredService<T>();

    private void PreviewFeaturesMode_Changed(object? sender, EventArgs args)
    {
        if (_previewFeaturesMode?.IsEnabled == true)
            ShowTriggerPane();
        else
            HideTriggerPane();
    }

    private static void ShowTriggerPane()
    {
        try
        {
            UIApplication? application = GetService<IRevitUiContext>().UIApplication;
            if (application is null || !DockablePane.PaneExists(TriggerListPaneUtils.PaneId)) return;
            DockablePane pane = application.GetDockablePane(TriggerListPaneUtils.PaneId);
            if (!pane.IsShown()) pane.Show();
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Failed to show the diagnostic-triggers pane");
        }
    }

    private static void HideTriggerPane()
    {
        try
        {
            UIApplication? application = GetService<IRevitUiContext>().UIApplication;
            if (application is null || !DockablePane.PaneExists(TriggerListPaneUtils.PaneId)) return;
            DockablePane pane = application.GetDockablePane(TriggerListPaneUtils.PaneId);
            if (pane.IsShown()) pane.Hide();
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Failed to hide the diagnostic-triggers pane");
        }
    }
}

