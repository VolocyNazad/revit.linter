# Module inventory

Read when: you need the project that owns a responsibility, or you add, move or delete a project.

Paths in this document are relative to the repository root.

Each project in the solution owns one primary responsibility, its contracts, its implementation and its
composition extensions. `src/` holds the modules; most are named
`Revit.Linter.<Area>`, and `VolocyNazad.Revit.Sugar` holds Revit API extensions outside the
`Revit.Linter.*` name space. The dependency direction, the abstraction seams and the interaction
contracts are in [module boundaries](../architecture.md#module-boundaries).

## Host

`Revit.Linter` is the add-in host: the `IExternalApplication`, the composition root, the ribbon and its
commands, the dockable panes, the logging setup and the Revit event adapters. Its
`Infrastructure/Services` implements the host seams that the modules consume, and
`RevitApplicationEvents` is its Revit event adapter: it takes the Revit objects from `IRevitContext`,
owns the single subscription to the application events and their handlers, and pairs every add with its
removal. `RevitEventSource` also implements `IDocumentLifecycleOccurrenceSource` and publishes document
lifecycle events (`Opened`, `Saved`, `Synchronized` after success and `Closing`). The host references
`Revit.Linter.DevDiagnostics` only in a Debug configuration.

## Core and shared contracts

`Revit.Linter.Core.Abstractions` owns the shared diagnostic surface that compiles without Revit: rule
models, rule types, severity, parameters and fix/visualization pipeline definitions, the findings heat map
aggregation and fixed colour table, the diagnostic identity, state, tags, verdict and feedback models,
documentation pages, UI activity facts, product identity, the shared search matching rule, the update
notification model shared with the updater by source link and the host seams that carry no Revit type. Feature-specific contracts live with the owning module instead: the
configuration-reading contracts and built-in state overrides in `Revit.Linter.ConfigurationPath`, the new
diagnostic offer and preview-check mode in `Revit.Linter.DiagnosticListPresenter.Interactions`, the
experimental-feature mode in `Revit.Linter.PreviewFeaturesPresenter.Interactions`, and the suppressed
notices in `Revit.Linter.Presentation.State`. It targets `netstandard2.0` and must not reference the Revit
API, WPF or the Revit SDK.

`Revit.Linter.Core` owns the Revit-facing contracts of the same surface: element and document
diagnostics, their filters and fixes, visualization pipelines, contexts and the findings heat map service,
catalog and registration types, and the session catalog scope that narrows the published checks for a
guided session and hides its checks outside one. A Revit-free type stays there only when it belongs to one of those clusters.

The host seams live in `Revit.Linter.Core.Abstractions`: `IRevitEventSource`, `IClipboardService`,
`IShellLauncher`, `IDocumentationLauncher`, `IUserInterfaceActivityStream`,
`IFormulaCompilationNotifier`, `IDocumentEventSuppression`, `IDocumentLifecycleOccurrenceSource`, whose
event carries the document title rather than the Revit document, and `IApplicationEnvironment`, the
single contract for the Revit version, Revit build and add-in version. `IDocumentProvider`,
which returns `Document`, `IRevitIdlingScheduler`, which takes `UIApplication`, and
`IVisualizationViewProvider`, which returns `View3D`, stay with the Revit-facing contracts in
`Revit.Linter.Core/Abstractions`. Their implementations live in
`src/Revit.Linter/Infrastructure/Services` and the host registers them. `IVisualizationViewService`
also stays there, and its implementation lives in `Revit.Linter.ElementVisualization` because it
depends only on `Document`; the module registers it. Modules depend only on the contracts. The host's Revit-free decisions are covered by `Revit.Linter.Tests`: the diagnostics pane
visibility that survives the switch to the zero-document state.

`Revit.Linter.DiagnosticReportPresenter.Interactions` holds the contracts other modules and the host
use for that presenter (`IDiagnosticReportPresenter`), so no consumer references the presenter project
for them. A presenter that needs such an outward contract gets a matching `<Module>.Interactions`
project instead of exposing it from its implementation assembly. `Revit.Linter.ElementContextMenu.Interactions`
owns the element context menu contract (`IElementContextMenuActions`, its fix and ignore entries and its
scopes): the context menu adapter depends only on that contract, and the report presenter implements it.

## Supporting projects

`src/IDotUnderstand` is the localization framework runtime (`IDotUnderstand` namespace:
`LocalizationResourceReader`, `[GenerateLocalizedProperties]`, missing-key event args).
`src/IDotUnderstand.Generator` is the Roslyn incremental generator and key analyzer. The root
`Directory.Build.props` and `Directory.Build.targets` wire both into every source project and drive
the build through `LocalizationScope`, `LocalizationRootNamespace`, `LocalizationNamespace`,
`LocalizationRuntimeNamespace`, `LocalizationAssemblyName`, `LocalizationSourceFolder` and
`LocalizationRepositoryRoot` MSBuild properties. The generator produces typed localized properties,
static `Strings` accessors, format methods and `*Localizations` helpers, supports additional resource
types and generic types, and reports `LOC001`-`LOC006`; its tests live in
`tests/IDotUnderstand.Tests`.

`Revit.Linter.Localization` is the code-only library that declares the shared vocabulary accessor
types (`DiagnosticSeverityLocalizations`, `DiagnosticTargetTypeLocalizations`,
`DiagnosticReportExportLocalizations`, `DiagnosticReportFilterLocalizations` and
`HelpToolTipLocalizations`). It has no `.resx` files of its own and is referenced by the projects
that use those shared accessors (`Behaviors`, `DiagnosticListPresenter`,
`DiagnosticReportPresenter`, `DiagnosticTriggers` and `BatchCheckPresenter`).

There is no explicit resource project. The root build targets build the
`Revit.Linter.Localization.Resources` assembly implicitly for the `Revit.Linter` scope: the shared
vocabulary `.resx` files live in `src/Revit.Linter/Resources`, feature resources stay next to their
owners, and the host and test projects copy the generated assembly and its `ru` satellite into their
output. The host and tests rely on the reader's automatic assembly resolution; the other source
projects get the resources assembly through the host. The root build targets keep the generated
`Revit.Linter.Localization.Resources.dll` outside ILRepack through `RepackBinariesExcludes`.

`Revit.Linter.ElementContextMenu.Generator` is the in-repo Roslyn incremental generator that emits the 192 fix
and 192 ignore external command classes of the element context menu, each class in its own generated file.
`Revit.Linter.ElementContextMenu`
references it as an analyzer, so the slot classes stay out of the source tree; its tests live in
`tests/Revit.Linter.ElementContextMenu.Generator.Tests`.

`Revit.Linter.SerilogEnrichers` adds the Revit context to a Serilog event: the Revit version, build, user
name and language, the add-in id and the document title, path and model path. The host registers the
enrichers in its logging setup.

## Configuration

`Revit.Linter.DiagnosticConfiguration` owns the configuration file envelope, YAML reading,
type-specific rule validation and the comment-preserving text editor used to write configuration
changes. It is Revit-independent; `Revit.Linter.ConfigurationPath` keeps the Revit-version-aware paths
behind `IConfigurationPaths`, file discovery and change watching, owns the configuration-reading
contracts (`IDiagnosticConfigurationService`, the configuration error and problem sources,
`DiagnosticConfigurationFileProblem`, `IDiagnosticStateEditor` and `IBuiltInDiagnosticStateProvider`),
delegates format work to it, and applies check state changes through `DiagnosticStateEditor`, which
updates the shared diagnostic state after a successful write.
`Revit.Linter.DiagnosticTriggerConfiguration` owns the trigger configuration format for `triggers.config.yaml`:
its models, YAML reading, validation and default merging. It is Revit-independent and does not depend on
the diagnostic configuration format.
The validation and dispatch rules are in
[configuration and diagnostics](../architecture.md#diagnostics-and-reports).

## Document data

`Revit.Linter.DocumentQueries` owns the document queries shared by diagnostics (all elements, elements
of a class, element types, element geometry) and the typed `DocumentQueryKey` under which their results
are kept in the transaction cache. Diagnostic modules, the diagnostic service and the dependency
definers reach `IRevitTransactionMemoryCache` only through its `IDocumentQueryService`; the query keys
and their caching rules are in [diagnostics and reports](../architecture.md#diagnostics-and-reports).
It also exposes `MepConnections`, the one reading of the elements joined to an element through MEP
connectors: it asks `Connector.AllRefs`, because Revit refuses `Connector.IsConnected` for a logical
connector.

`Revit.Linter.ParameterValues` owns the parameter value model used by configuration-driven logic. It
resolves a parameter identifier (a `BuiltInParameter` name, a shared parameter GUID or the display
name) and converts between the Revit storage value and the formula value. Reading and writing are
explicit operations with a stable failure code instead of a written default value; the conversion
guarantees are in [parameter values](../architecture.md#parameter-values).

`Revit.Linter.ReportMessaging` holds the shared report message template parser (`Template` + `Args` to
cached plain text and text parts with element links) and the typed WPF message view used by the
diagnostic and fix report presenters. The project has no compile-time dependency on the Revit API;
presenters adapt `ElementId` values through the generic link factory.

`Revit.Linter.Languages` owns the formula grammar and, in `Factories`, the factories that compile
configuration formulas into document predicates, element functions and native element filters. The
diagnostic modules share them through `AddFormulaFactories` and compile the formulas of every
configured rule while they register it. The runtime factories keep their fallback for any remaining
compile failure, logged and reported through `IFormulaCompilationNotifier`, which shows an inline alert
in the Diagnostics pane.

## Presentation

`Revit.Linter.Presentation` holds shared WPF composition infrastructure. Its `ViewLocatorExtension`
resolves an embedded view from DI by the corresponding view-model type; it is used only at module
composition boundaries, not as a general service locator.

The project also holds the view-model bases in `ViewModels` (`InitializableObservableObject` with the
initialize and deinitialize commands, `RevitInteractionViewModel`, which observes the host-published
`IRevitEventSource` events and reports them as `RevitEventType`, and `SearchPaneViewModel`, which
exposes the shared search text, switches and history of a table pane), `ReportRowViewModel` for the
diagnostic and fix row state, `ReportPaneViewModel<TRow>` for the document filter, row age clock and
saved-document rename shared by the report panes, `FilteredRowCollection` for the collection-view,
sort and filter plumbing shared by the list panes, and `BindingProxy` for bindings outside the visual
tree.

`Revit.Linter.Presentation.State` owns the per-user presentation state of the linter: the table view
and column state, the permanent notice suppressions and the report export setting. The presenters
share one store, and `Revit.Linter.Presentation` keeps only the shared WPF infrastructure. Its
`Abstractions` and `Services` hold
`ITableColumnsService`, which stores the `columns.yml` choice and widths and the temporary reveal of a
guided step, and `ITableStateService`, which stores the search text, the search switches, the disabled
filters and the sort order of each table in `tables.yml`. `ViewModels` holds the column popup and the
shared table search state (`TableSearchState` with its history and switches), `Models` holds the table
and column keys and the stored settings, and the `TableColumns` attached properties
apply the choice and the widths to a `DataGrid`. Only data columns carry a key, so the action icon
columns always stay visible and keep their fixed width. The panes restore the table view when they
initialize, and `FilteredRowCollection` in `Revit.Linter.Presentation` saves a column sort applied by
the user and restores it when it attaches the rows.

`SuppressedNotices` in the same project implements `ISuppressedNotices` from
`Revit.Linter.Presentation.State/Abstractions/Services` and remembers the permanent **Don't show again** choice of
a notice or a dialog in `suppressedNotices.yml`. The identity belongs to the caller, so an inline alert
and a modal dialog share one store without knowing how the other is drawn. The dialog requests carry an
optional `SuppressionId`: a suppressed informational dialog stays closed, and a suppressed confirmation
counts as accepted.

`ReportExportSettings` in the same project keeps whether a saved report opens at once in
`reportExport.yml`; the report and batch-check presenters read it, and the Settings window writes it.

`Revit.Linter.Presentation.State` also holds the samples that several presenters show at design time:
`DesignData/` keeps `TableColumnsDesignData` and `TableColumnDesignData`, the designer counterpart of
the shared column popup, so a presenter keeps only the samples of its own views. It references
`Revit.Linter.Core.Abstractions` and `VolocyNazad.ValueStore` and does not use the Revit API.

`Revit.Linter.Presentation` also owns the inline alerts. `IAlertService` in `Abstractions/Services` holds an
alert with its `AlertPlacement` and the work of its action buttons and close button; `AlertService` in `Services`
keeps them, `AlertQueueViewModel` keeps the single visible alert of one placement and its position, and
`AlertViewModel` shows it. `SharedThemeResources` draws it through `LinterAlertTemplate` in the Info, Success,
Warning and Error tones with a `1 / N` counter and previous/next arrows when several alerts wait; handling the
current alert brings the next one. A pane places its queue above the tool bar. Other panes use the same service
when they need a status message instead of drawing their own banner. External changes of the diagnostic and
trigger configurations raise alerts in the Diagnostics and Schedule panes under one identity per configuration,
so a newer change replaces the older one and shows its date.

It references `Revit.Linter.Core` and the Revit API for the row type's element identifiers,
`Revit.Linter.ReportMessaging` for the shared message parser, and `Revit.Linter.Presentation.State` for
the table view the collection restores.

The dependency properties of this project, of `Revit.Linter.Presentation.State`, of
`Revit.Linter.Behaviors`, of `Revit.Linter.ReportMessaging` and of `Revit.Linter.ThemeManaging` are
declared with the `VolocyNazad.Wpf.DependencyPropertyGenerator` package: the registration, the CLR
property or the `Get`/`Set` accessors, the XML documentation and the callback wiring are generated
from `[GenerateDependencyProperty<T>]` and `[GenerateAttachedDependencyProperty<T>]`. The generator
runs during markup compilation as well; only declarations it cannot express, such as `AddOwner`, stay
hand-written, as the [presentation policy](../policies/presentation.md) explains.

`Revit.Linter.OpenedDocuments` owns the shared opened-document selector of the report and fix panes. It
exposes the selector through `IOpenedDocuments` and the stable `OpenedDocument` item model, so the panes
bind to the contract and never reference the selector view model; the view model keeps the Revit-aware
refresh of the open document list. The panes show it through `DocumentSelector` from
`Revit.Linter.ThemeManaging.Controls`, which binds to the contract and to the target document title of
the pane. A save under another name refreshes the list, and the presenters rename the rows that already
show the findings of that document, so the findings stay in place.

Each presenter project keeps the design-time data of its views next to them in `DesignData/`
(`<ViewName>DesignData` classes wired through `d:DataContext` with `IsDesignTimeCreatable`); they exist
for the XAML designer only, mirroring the binding paths and localized resources of their view.

`ViewLocatorExtension` resolves the design-time view and its data for a composed sub-view when the
designer has no service provider, and views, windows and dialogs whose runtime constructor needs
services keep a public parameterless design-time constructor. The view, view-model and design-time
rules are in the [presentation policy](../policies/presentation.md).

`Revit.Linter.ThemeManaging` owns the look shared by all views and depends on no control library. It
references `Revit.Linter.Core.Abstractions` for the shared search matching rule and
`Revit.Linter.Behaviors` for the help tooltips of the search switches.
`SharedThemeResources` is the single resource dictionary with the palette and the style and template of
every control the add-in uses; each root view merges it instead of declaring colors or restyling
controls itself. Views refer only to its `Linter*` keys and take the font and the colors from the
`LinterViewRoot` style set on the root element.

Colors live in `LightPalette` and `DarkPalette` next to it: both declare the same `Linter*Brush` keys,
and styles reference them only through `DynamicResource`.

`IThemeService` calls `SharedThemeResources.ApplyTheme` for registered element trees when the Revit
theme changes, and reports the theme in effect. `IIconFactory` draws an `IconKind` outline as a frozen
bitmap in the accent color of the current theme, for a host that cannot show a WPF element, such as a
Revit ribbon button. `Controls` holds what the styles need beyond WPF: `PathIcon` with its `IconKind`
outlines (from Material Design Icons, Apache License 2.0), the `Hint.Text` attached property for the
empty text box hint, `SearchTextBox`, whose shared template combines the search field with the two
search switches and shows the recent-search list supplied by its `History` property, filtered with
`SearchTextMatcher` under its `MatchCase` and `MatchWholeWord` properties, in the popup below the field,
`ColumnsMenu`, whose shared template owns the column chooser button and popup and reads the column list,
reset action and tooltip texts through its dependency properties, `DocumentSelector`, whose shared
style presents the open-document radio list while the view sets its items, selection and tooltips, and
`FindingCodeText`, whose dependency properties carry the obsolete state, severity and tooltip texts of a
finding code.

`DocumentationPage` in `Revit.Linter.Core.Abstractions` names a Wiki page by its English and Russian
page names and builds its address for the current UI culture. Diagnostic registrations carry the page of
their module, ribbon buttons use it for F1 help, and the report and diagnostics rows open it; a renamed
Wiki page must be renamed in the code that refers to it.

`HelpToolTip` in `Revit.Linter.Behaviors` gives a pane control a ribbon-like tooltip through attached
properties (title, description, note). F1 while a tooltip is open executes its inherited `HelpCommand`,
set once on the root of a view. `PopupToggleBehavior` keeps a tool bar popup in step with the toggle
button that opens it, including closing the popup when the user clicks outside it. View models open
pages through `IDocumentationLauncher`, implemented by the add-in host.

## Diagnostics and reports

`Revit.Linter.Diagnostic` owns the diagnostic run: the catalog and its snapshot, the ordered run steps,
progress and duration reporting, the collected findings and the service that starts and stops a run.
`IDiagnosticService` and `IDiagnosticRun` are its contracts; the module does not reference WPF.

`Revit.Linter.DocumentDiagnostics` owns the built-in document checks (`DOC001`, `DOC003`, `DOC004`,
`RVT001`, `RVT002`), their document filters, the preview-view fix and the registration through
`AddDocumentDiagnostics`.

`Revit.Linter.ElementDiagnostics` owns the built-in element checks (`SHRD`, `ARCH`, `SYST` and `RVT003`),
their element and document filters, the shared show/select/cut visualization pipelines and the
registration through `AddElementDiagnostics`.

`Revit.Linter.UserDiagnostics` registers the `type: custom` rules from the configuration and compiles
their `takeDocument`, `take` and `check` formulas through `Revit.Linter.Languages`; a rule that cannot be
compiled is reported and skipped without stopping the other rules.

`Revit.Linter.ParameterElementDiagnostics` registers the `type: parameter` rules, checks the project
parameter elements they name and the per-parameter element fill checks they generate, and validates the
parameter identifier, group and category names.

`Revit.Linter.CollisionDiagnostics` registers the `type: collision` rules: it takes `take`, `andTake`,
`groupBy` and `includeLinks` into account, reads bounding boxes and geometry, and can skip elements joined
by connectors or nested in the same placed family.

`Revit.Linter.ProjectParameterManaging` adds or updates shared project-parameter bindings in a project
document and reports whether a requested binding is already configured. The host registers it in the
composition root, and its Revit tests live in `tests/Revit.Linter.ProjectParameterManaging.RevitTests`.

`Revit.Linter.DiagnosticListPresenter` owns the Diagnostics pane and the offer of the built-in diagnostics that
appeared after the user's last start. Its contracts with other modules live in
`Revit.Linter.DiagnosticListPresenter.Interactions`: the host, the diagnostic service and the other panes
consume `INewDiagnosticOffer` and `IPreviewMode` from that project without referencing the pane implementation;
the planning models that compare the current codes with the seen ones live in
`Abstractions/Models` of the presenter. `NewDiagnosticOffer` keeps the seen codes in `newDiagnostics.yml`, writes
`isActive: false` for the new ones before the panes read the catalog, marks their rows as new and raises the
inline alert that enables them; the first start records the catalog of that start, so a fresh installation
keeps the product defaults. It also remembers the checks introduced as preview: when one becomes regular and is
off, the normal offer returns it, and a check that is on stays on. The presenter also owns `PreviewMode`, the
per-user switch of the checks still in development: the identity's `IsPreview` flag marks a built-in check and
derives the `Preview` display tag, `DiagnosticCatalogSnapshotFactory` hides the preview checks while the mode is
off, and a new preview check is offered together with the mode or, with the mode already on, runs and is only
announced. The gear popup of the pane shows the mode.

`Revit.Linter.DiagnosticTriggers` owns the trigger runtime: `TriggerConfigurationService` watches and
compiles `triggers.config.yaml`, `DiagnosticTriggerCoordinator` evaluates document lifecycle events and
local time schedules, resolves the document named by a lifecycle event through `IDocumentProvider`,
asks for confirmation and serializes triggered runs, and `TriggerReportExporter` writes or sends their
reports. Local destinations use `IDiagnosticReportExportWriter`, while HTTP destinations are rendered by
`IDiagnosticReportContentRenderer` and posted through `ITriggerReportTransport`, implemented by
`HttpTriggerReportTransport` in the host. `Revit.Linter.DiagnosticTriggersPresenter` shows the combined confirmation prompt, which lists the triggers of the document and always offers Run, Later and Skip (closing omits Later), and the Schedule pane (`TriggerListView`), which hosts the shared run control, reads and updates the list through `ITriggerList`, formats document filters for display, uses the shared search, filters, column selection and saved table view, and uses `TriggerConfigurationEditor` to persist `isActive` and delete triggers without reformatting the file. The host
publishes document lifecycle events through `IDocumentLifecycleOccurrenceSource`; the trigger format models,
validation and default merging live in `Revit.Linter.DiagnosticTriggerConfiguration`. Its headless tests are
`tests/Revit.Linter.DiagnosticTriggers.Tests`.

`Revit.Linter.DiagnosticReportPresenter` owns the Diagnostic results pane: its view model and rows, the
refresh scheduler, the severity filter, navigation and visualization actions, fixes, check settings, the
findings heat map and the pane's inline notifications for heat map and visualization feedback. It implements `IElementContextMenuActions` from `Revit.Linter.ElementContextMenu.Interactions`:
it composes the unique fixes and per-check ignores of the findings shown for the selected elements, and applies
a chosen entry in the chosen scope in the current Revit API context. Its headless menu-composition tests live
in `tests/Revit.Linter.DiagnosticReportPresenter.Tests`.

`Revit.Linter.FixReportPresenter` owns the Fix results pane: its view model, the rows of one session and
the element selection actions.

`Revit.Linter.RunDiagnosticPresenter` owns the run control and the progress window: the run, stop and
batch-check commands, the progress view model and the pane activation seam. The five pane views compose
its `RunDiagnosticViewModel` through `ViewLocatorExtension`.

`Revit.Linter.DiagnosticReportProvider` and `Revit.Linter.FixReportProvider` are the in-memory report
hubs: `IDiagnosticReportSender` and `IDiagnosticReportReceiver`, `IFixReportSender` and
`IFixReportReceiver` carry a report from the service that produced it to the pane that shows it.

`Revit.Linter.DevDiagnostics` holds only the development checks that exercise the offers above. It registers
`DEV001`, an empty regular check, `DEV002`, an empty preview check that stays known and shows only the preview
mark, and `DEV003`, an empty preview check that is new on every Debug start and shows both marks; all three
produce no findings. The host references the project only in a Debug configuration, so the release add-in does
not ship it. A Debug start also forgets what the previous start recorded about `DEV001` and `DEV003`: it drops
their codes from `newDiagnostics.yml` and their `builtIn` entries from `diagnostics.config.yaml`, so both offers
appear after every restart. `DEV002` gets an explicit `builtIn` entry instead, so the offer planner treats it as
the user's own choice and leaves its row with the preview mark alone. The preview mode is left as the user set
it, so the preview check is offered while the mode is off and only announced while it is on. The codes are
beyond the localization resources on purpose and the checks exist only to make the offers visible without
waiting for a real check.

`Revit.Linter.TypeCatalogDiagnostics` owns the family type catalog checks (`SHRD0046`, `SHRD0047`,
`SHRD0048`, `SHRD0049`), the catalog reader and writer, the fixes that move types or parameters
between the family and the catalog, and the watch of the catalog file of every open saved family: a
change of that file becomes an element change of the family element, published through
`IElementChangesSender`, so the report checks the family again. It registers through
`AddTypeCatalogDiagnostics`, depends on `Revit.Linter.Core`, `Revit.Linter.ElementChangesProvider`,
`Revit.Linter.ElementVisualization` and `IDotUnderstand`, and uses the Revit API. Its
Revit tests live in `tests/Revit.Linter.TypeCatalogDiagnostics.RevitTests`; the headless tests of the
path rule and the file watch live in `tests/Revit.Linter.TypeCatalogDiagnostics.Tests`.

`Revit.Linter.SizeTableDiagnostics` owns the family size lookup table checks (`DOC002`, `DOC005`,
`DOC006`, `DOC007`), their filters, the unused-table fix and the formula reader. It registers through
`AddSizeTableDiagnostics`, depends on `Revit.Linter.Core`, `IDotUnderstand` and the Revit API,
and does not use `DocumentQueries`. Its Revit tests live in
`tests/Revit.Linter.SizeTableDiagnostics.RevitTests`; the headless formula reader tests live in
`tests/Revit.Linter.SizeTableDiagnostics.Tests`.

`Revit.Linter.FragileFamilyParametersDiagnostics` owns the fragile family parameter check (`SHRD0043`),
its filters, its select-only visualization pipeline and the probing helpers that change and roll back the
family. It registers through `AddFragileFamilyParametersDiagnostics`, depends on `Revit.Linter.Core`,
`Revit.Linter.DocumentQueries`, `Revit.Linter.ElementAccentor`, `Revit.Linter.ElementVisualization` and
`IDotUnderstand`, and uses the Revit API. Its Revit tests live in
`tests/Revit.Linter.FragileFamilyParametersDiagnostics.RevitTests`.

`Revit.Linter.DiagnosticReportExporting.Core` owns the Revit-free and WPF-free report export: the shared
export document contract, the CSV/JSON/YAML/HTML exporters behind `IDiagnosticReportExporter`,
`IDiagnosticReportExportWriter`, which writes a report to a caller-chosen path, and
`IDiagnosticReportContentRenderer`, which renders the same formats to bytes for transport without a
file. The host implements `IApplicationEnvironment` once and the run, batch-check and trigger reports
consume it.

`Revit.Linter.DiagnosticReportExporting` is the interactive adapter: `IDiagnosticReportExportService`
suggests a file name, asks for the file through `ISaveFileDialogService` and hands the path to the
writer. The presenter supplies plain finding data with cultures and labels and keeps the
`DiagnosticReportExportedActivity` publishing. Neither project references the Revit API; only the
interactive adapter uses WPF. The ownership rules are in
[diagnostics and reports](../architecture.md#diagnostics-and-reports).

`tests/Revit.Linter.CollisionDiagnostics.RevitTests` owns the collision fixture builder: it creates a
host document with two shared-coordinates links whose walls, floors and system runs overlap the host
content, covering volumetric and touch-only hits and no-collision controls. The builder lives in the
test project instead of a product module, so the add-in ships no test code and the diagnostics tab has
no test-tooling panel.

## Element operations

The host observes the Revit `DocumentChanged` event, ignores rolled-back transactions and diagnostic
probes, and sends the added, modified and deleted elements through
`Revit.Linter.ElementChangesProvider`, the in-memory hub that raises them to the subscribers that refresh
a report. `Revit.Linter.ElementDependencyDefiners` defines which dependent elements count as part of a
change, covering hosts and their types, groups, inserts, insulation, MEP connections and nested families,
so a change to one element refreshes the findings of the elements that depend on it.

`Revit.Linter.ElementAccentor` owns atomic, reversible element interaction and graphics operations such
as show, select, isolate, crop, per-element and per-category overrides and temporary-filter overrides.
It also owns the visualization transaction, stale-filter cleanup and workshare-check helpers shared by the
visualization pipelines and the heat map.
`Revit.Linter.ElementVisualization` composes those operations into diagnostic visualization pipelines and
restores their sessions in reverse order; the session and reversal rules are in
[element highlighting](../architecture.md#element-highlighting). It also assembles the element diagnostic
registrations of a module from that module's implementation types, so the built-in and type catalog checks
share one registration path, and provides the select-only pipeline base for findings with no model geometry
to show.

`Revit.Linter.ElementContextMenu` is the Revit 2025–2027 element context menu adapter. It depends only on
`Revit.Linter.ElementContextMenu.Interactions`, `Revit.Context` and the Revit API. Its
`ElementContextMenuRegistration` takes `IRevitContext`, `IElementContextMenuActions` and the logger through
dependency injection and registers the creator with the localized diagnostics title, which Revit shows as the
submenu title; inside the submenu the creator adds the fix and ignore groups and their scopes. The slot
external commands run a chosen entry and take their actions from the context configured by
the registration, because Revit instantiates a command by its class name without arguments. The module
registers through `AddElementContextMenuModule()` and does nothing on Revit 2021–2024. Its live Revit tests
live in `tests/Revit.Linter.RevitTests`.

`Revit.Linter.ElementHeatmap` owns the findings heat map: it filters the report targets to the model
elements that the visualization view displays, groups them by the fixed severity and count colours, colours
them through reversible per-element overrides, makes every other model element 99% transparent through its
own reversible override, and hides the levels, scope boxes, grids and untargeted linked models while the map
is applied. It registers through `AddElementHeatmap`, depends on `Revit.Linter.Core`,
`Revit.Linter.ElementAccentor` and `IDotUnderstand`, and its Revit tests live in
`tests/Revit.Linter.ElementHeatmap.RevitTests`.

The diagnostic report presenter obtains the persistent `Revit Linter — Visualization` isometric view
and passes it to the pipeline. The host owns the `RevitAPIUI` seam and activation behind
`IVisualizationViewProvider`, and `Revit.Linter.ElementVisualization` owns the document-bound creation
and preparation behind `IVisualizationViewService`, keeping `RevitAPIUI` calls out of the presenter.
The visualization view starts without the default template of its view type, and a template a user
assigns to it that locks the detail level or the display style only leaves those settings unchanged
instead of failing the visualization. When a built-in finding's target is itself a view, the presenter
instead passes that view and applies the target-view pipeline in it, so the visualization opens the
found view and creates no isometric view. The pipeline activates
the view only after the steps declared before the first step that needs it on screen are committed,
because Revit rejects an active-view change inside a transaction.

`Revit.Linter.ElementFixing` composes configuration-driven destructive fix steps into fixes consumed by
the diagnostic report presenter. A configured step deletes its element sets or writes one parameter
value per element, and the value formula is compiled once when the rule is registered; the execution
rules are in [element fixing](../architecture.md#element-fixing).

`Revit.Linter.ElementIgnoring` owns the ignore list behind `IIgnoreElementDetector`,
`IIgnoreElementProvider` and `IIgnoreListManager`; storage details never leave the module. The entries
live inside the document as Extensible Storage on a single `DataStorage`, with one entry per element and
diagnostic code or per document and code.

`Revit.Linter.IgnoreListPresenter` shows the ignore list of the active document in its own dockable pane,
where entries can be selected or removed, and reaches the list only through `IIgnoreListManager`. The
storage and cache rules are in [element ignoring](../architecture.md#element-ignoring).

## Experimental features

`Revit.Linter.PreviewFeaturesPresenter` owns the mode for whole features that are still in development and
its settings window. The mode is separate from the preview checks: `PreviewFeaturesMode` stores the
per-user choice in `previewFeatures.yml` and publishes it through `IPreviewFeaturesMode` from
`Revit.Linter.PreviewFeaturesPresenter.Interactions`, the modeless
settings window switched from the ribbon **Settings** button explains the experimental features, and the shared run
control of the panes shows its batch-check button only while the mode is on. The window keeps one instance;
a second call brings the open one forward. The feature entry point is `IPreviewFeatures` of
`Revit.Linter.PreviewFeaturesPresenter.Interactions`, so the ribbon command and the run presenter never
reference the window implementation. Its `ShowBatchCheck` delegates to the `IBatchCheckPresenter` contract of
`Revit.Linter.BatchCheckPresenter.Interactions`, so the preview presenter never references the batch-check
implementation. Its headless tests are `tests/Revit.Linter.PreviewFeaturesPresenter.Tests`.

`Revit.Linter.BatchCheckPresenter` owns the batch check of saved family files: the window asks for `.rfa`
files, the runner opens each file with `Application.OpenDocumentFile`, which keeps the document invisible,
runs every enabled check through `IDiagnosticService.Collect` and closes the document without a save, one
file per Revit idle step. The window is modeless, shows the state of every file, stops between files on
**Cancel** and closing it cancels the batch. The runner takes the idle step and the Revit application
through the narrow `IRevitStepScheduler` and `IRevitDocumentHost` seams, so neither the runner nor its Revit
tests touch the Revit UI assembly. While a file is open, the batch suppresses the document events of the
host, so the panes, the document selector and a guided session do not react to a document the batch opened
for itself. Findings are rendered while the document is open and kept as plain rows, so they
outlive it; a file that is already open or is not a family document gets a report row, and a file that
cannot be read gets an error row instead of stopping the batch. At the end the window offers one report
through `IDiagnosticReportExportService`. Run durations are not recorded, because the checks pane shows the
active document only.

The project depends on `Revit.Linter.Diagnostic`, `Revit.Linter.DiagnosticReportExporting`,
`Revit.Linter.DiagnosticReportProvider`, `Revit.Linter.ReportMessaging`, `Revit.Linter.DialogPresenter`,
`Revit.Linter.Presentation.State`, `IDotUnderstand`, `Revit.Linter.ThemeManaging`,
`Revit.Linter.Behaviors`, the Core projects and the Revit API. Its headless tests are
`tests/Revit.Linter.BatchCheckPresenter.Tests`; the Revit-side tests of opening, checking and closing a
family are in `tests/Revit.Linter.BatchCheckPresenter.RevitTests`.

## Onboarding

`Revit.Linter.WelcomePresenter` owns the first-run welcome wizard, its example configuration
installation and the tutorial sample handling. `Revit.Linter.PracticalTourPresenter` owns the optional
practical tour, its managed `TOUR001` configuration and its dockable pane; its contracts live in
`Revit.Linter.PracticalTourPresenter.Interactions`, so the wizard and the host depend on `IPracticalTour`
without referencing the presenter implementation.

Both presenters share the per-user onboarding state (`welcomeSettings.yml` in the settings value store)
owned by `Revit.Linter.OnboardingState`: it keeps the completed wizard version, the example offers per
Revit version and the resumable practical-tour progress per Revit version.

The installed examples are the `diagnostics.config.yaml` and `triggers.config.yaml` files under
`wiki/examples/configuration/` (English) and their `ru/` subfolder, embedded as resources; the trigger
example is installed into `examples\` alongside the diagnostics one and is read by the trigger
configuration service after the user file. The **Examples** step also installs the
check blocks generated from the ADSK Revit 2021 project templates, stored under
`wiki/examples/template-checks/`: each block holds one project-parameter rule and one element fill
check for every text parameter of the template. The blocks ship in two editions: the root `en/` and
`ru/` folders use the Revit 2021-2023 `PG_*` parameter group spelling, and `2024/en/` and `2024/ru/`
hold the same rules with the ForgeTypeId group values of Revit 2024 and newer. The step offers the
blocks on every supported Revit version and installs the edition matching the running version. The
selected blocks are appended to the same installed example file, so the element checks stay in place
and the installed checks are marked as examples.
The host supplies the ribbon tab name, pane
and link actions through `IWelcomeHost`, and the tour's pane, notification and diagnostics-filter
actions through `IPracticalTourHost`.

The wizard's headless rules (example composition, installation into `examples\` with a different
existing file backed up to a `.bak-<timestamp>` copy, first-run state) are covered by
`Revit.Linter.WelcomePresenter.Tests`, and the tour's state machine and managed configuration by
`Revit.Linter.PracticalTourPresenter.Tests`; the WPF views themselves are not.

The wizard content version is raised so an upgraded user is offered the examples step again once per
Revit version. Debug builds show the whole wizard on every Revit start; release builds show only the
steps the user has not seen. The practical tour observes neutral completed UI facts published through
`IUserInterfaceActivityStream`; diagnostic presenters do not reference welcome or practical-tour presenter
types.

Its WPF emphasis is owned by a disposable highlight session, so closing or restarting the tour restores
every affected control. A non-blocking spotlight dims the surrounding pane, outlines the active target
and labels it as the next step; a button target additionally glows through its own element effect and
takes an accent frame.

The host also brings the required pane to the foreground; the tour is hosted in a right-side Revit
dockable pane and its registration and visibility remain host actions behind `IPracticalTourHost`.

The tour's managed state, its removal and the `TOUR001` ordering are in
[presentation](../architecture.md#presentation).

## Updater and installer

The updater lives in `updater/src/` and its tests in `updater/tests/`. `updater/Directory.Packages.props`
replaces the root central package versions for everything under `updater/`, so updater dependencies can
be versioned independently of the Revit add-in. `updater/Directory.Build.props` likewise replaces the
root one: the updater projects use `Microsoft.NET.Sdk` instead of `VolocyNazad.Revit.Sdk` and target
`net8.0-windows` explicitly, except the notification executable, which adds the Windows 10 version to
that target framework; all of them have plain `Debug`/`Release` configurations.

Nothing in the root solution references the updater projects; the add-in only starts
`Revit.Linter.Updater.exe` by path, and the release build publishes the updater project directly.

`Revit.Linter.Updater.Core` contains Revit-independent release discovery, stable-version comparison,
check scheduling, per-user state persistence, and single-instance coordination. `Revit.Linter.Updater`
is the short-lived executable entry point; it must remain free of Revit API dependencies. The build-unit
rules for `updater/` are in the [build and toolchain policy](../policies/build.md), and the runtime
update rules are in
[packaging, releases and updates](../architecture.md#packaging-releases-and-updates).

Its product icon is embedded in the executable and reused by the MSI registration shown in Windows
Installed Apps. Manual update checks run without a console window and always attempt to show a Windows
notification with the result. The updater derives comparison data from the numeric assembly version while
retaining the full GitVersion semantic version in logs and assembly metadata.

> **Note:** Windows App SDK activation registration can fail in a self-contained unpackaged process when
> its runtime resource DLL is unavailable. Notification display remains supported in that case, but action
> buttons are omitted because their callbacks cannot be delivered safely.

Updater policy is read from `Software\Policies\Volocy\Revit.Linter\Updater` in `HKLM` and then `HKCU`.
Machine values take precedence over current-user policy, user JSON settings, and built-in defaults. The
registry adapter is read-only; neither the updater nor the per-user installer provisions policy values.

The release pipeline publishes the updater and Windows App SDK notification runtime for `win-x64` as a
self-contained unpackaged application before MSI creation. The publish directory is an explicit
build-module result; installer generation must consume that result instead of relying on
configuration-specific paths under `bin`. Stable and preview releases use the same pipeline; the
preview workflow publishes the result with the pre-release flag and release notes built from the
pending changelog fragments instead of a changelog section.

Update discovery runs through GitHub's `/releases/latest` endpoint (`ProductIdentity.DefaultReleaseApiUrl`),
which returns only the latest published release that is neither a draft nor a pre-release; the client
also rejects draft and pre-release payloads. Only a newer **stable** version can produce an update.

The updater runs at Windows sign-in (at most once every 24 hours by default, subject to policy and user
settings) and on demand from the ribbon command, and shows one Windows notification per new stable
version with **Download**, **What's new**, **Later** and **Skip this version**. A version that was
already notified, skipped or postponed is remembered in the updater state. Every Revit start also
starts the updater in a one-shot startup-check mode; the updater writes the available version and
GitHub release page to a temporary result file and, when a newer stable version exists, the add-in
shows a **Close** / **Skip this update** / **Update** dialog. **Skip this update** persists the version
in the same updater state, so neither channel offers it again before a newer stable release. The
add-in itself never contacts GitHub and the command does not modify the model. What the download may
do is in [packaging, releases and updates](../architecture.md#packaging-releases-and-updates).

Release packaging produces one per-user MSI containing every supported Revit build and the shared
updater. It installs under `%LOCALAPPDATA%\Programs\VolocyNazad\Revit.Linter\`, creates version-specific
manifests under `%APPDATA%\Autodesk\Revit\Addins\<year>\`, and registers the updater under the current
user's `Run` key. The MSI has one stable `UpgradeCode`; its product code changes deterministically with
the stable product version. A preview MSI keeps its full version in the asset name (for example
`RevitLinter-3.6.0-preview.1.msi`) while using the numeric target version (`3.6.0`) as the Windows
Installer product version, so it shares the product code and installation identity of that stable
target and replaces the installed stable or preview build of the same target on the tester's machine.
The feature-tree installer UI keeps the per-user installation directory fixed.

Manifest assembly paths still use the effective MSI `INSTALLDIR`. The first unified installation also
detects and removes older per-Revit-version products by their legacy upgrade codes.

The MSI exposes one required `Core` feature and one optional feature per supported Revit year. A
`ProductName` lookup under `HKLM\SOFTWARE\Autodesk\Revit\Autodesk Revit <year>\Components` selects
installed versions by default; the feature-tree UI lets the user override that selection. Manifest
synchronization follows the requested feature states on install, repair and modify. Before any file
change, setup stops the short-lived updater and refuses to continue while a Revit process is running.

Product-wide identity (vendor, product and repository names, GitHub destinations, registry policy
location, updater synchronization name) is owned by `ProductIdentity` in
`Revit.Linter.Core.Abstractions` (`src/Revit.Linter.Core.Abstractions/ProductIdentity.cs`). The updater
and the installer compile the same file as a source link, so they stay independent build units without a
project reference to the Revit API.

Path composition stays with the owning module: `IConfigurationPaths` for user configurations
(`Documents\Revit Linter\<year>\`, `diagnostics.config.yaml`, `triggers.config.yaml`, `examples\`, `debug\`,
`tour\`), `UpdaterPaths` in
`Revit.Linter.Updater.Core` for `%LOCALAPPDATA%\Volocy\Revit.Linter\updater\` (`logs/`, `state.json`,
`downloads/`), `InstallerProduct` for MSI identity and manifest paths, and the composition root for add-in
logs (`...\logs\`) and the ValueStore settings directory (`%LOCALAPPDATA%\Volocy\Revit.Linter\settings\`).

Renaming the vendor, product or repository requires editing `ProductIdentity` only; the `build/` asset
name `RevitLinter-<version>.msi` mirrors `ProductIdentity.GetMsiAssetName`. The `version` is the
stable version for a stable release and the full preview version for a preview release; the updater
matches only the stable name and URL, so preview assets are never accepted as updates.
