# Architecture decisions

This document records stable architectural rules; implementation details belong in code and tests. Read it
with the [development policy](policies/development.md) and [repository guide](repository.md). Read when: a
module boundary, the Revit integration, a host seam or a runtime rule changes.

## Module boundaries

- Projects are small modules with one primary responsibility. A module owns its contracts, implementation
  and composition extensions.
- `Revit.Linter.Core.Abstractions` owns the part of the shared diagnostic surface that compiles without
  Revit; `Revit.Linter.Core` owns its Revit-facing contracts, including the `UIApplication` host seam
  (`IRevitIdlingScheduler`). The project contents are in the
  [module inventory](repository/modules.md#core-and-shared-contracts).
  - `Revit.Linter.Core.Abstractions` targets `netstandard2.0` and must not reference the Revit API, WPF or
    the Revit SDK; the add-in build consumes it, so it is the single definition of a rule and its pipeline
    shape.
  - A Revit-free type stays in `Revit.Linter.Core` only when it belongs to one of its clusters; otherwise it
    belongs to `Revit.Linter.Core.Abstractions`. The split follows the dependency on Revit, not the kind of
    type.
- `Revit.Linter.DiagnosticConfiguration` owns the configuration file envelope, YAML reading, rule validation
  and the comment-preserving text editor. It is Revit-independent.
  - `Revit.Linter.ConfigurationPath` keeps the Revit-version-aware paths behind `IConfigurationPaths`, source
    precedence, change watching, the configuration-reading contracts and the built-in state overrides, and
    delegates format work to this module.
- `Revit.Linter.DiagnosticTriggerConfiguration` owns the trigger configuration format, YAML reading, validation and
  default merging for `triggers.config.yaml`. It is Revit-independent and does not depend on the
  diagnostic configuration format.
- The configuration file is hand-documented: comments, `section` markers, key order and quoting are part of
  the user-facing file. Writers patch the affected text spans instead of serializing the parsed model; the
  shared editor guarantees that invariant for both writers.
- Product-wide identity segments (vendor, product, repository, registry policy, updater synchronization) are
  owned by `ProductIdentity` in `Revit.Linter.Core.Abstractions`; path composition stays with the owning
  module. Independent build units (`updater/`, `installer/`) compile the same source file via link instead
  of taking a project reference.
- Cross-project consumers depend on contracts under the owning project's `Abstractions/` namespace, not on
  its infrastructure implementation.
- Interaction seams are owned explicitly:
  - A contract a module publishes to other modules stays in its `Abstractions/` when consumers may
    reference the module.
  - When a consumer must not reference the implementation project, the contract lives in a
    `<Module>.Interactions` project (`Revit.Linter.DiagnosticListPresenter.Interactions`,
    `Revit.Linter.DiagnosticReportPresenter.Interactions`, `Revit.Linter.ElementContextMenu.Interactions`,
    `Revit.Linter.PreviewFeaturesPresenter.Interactions`).
  - Cross-cutting contracts implemented by the host live in `Revit.Linter.Core.Abstractions`
    (`IRevitEventSource`, `IClipboardService`, `IShellLauncher`, `IDocumentationLauncher`,
    `IUserInterfaceActivityStream`, `IFormulaCompilationNotifier`, `IDocumentEventSuppression` and
    `IDocumentLifecycleOccurrenceSource`, whose event carries the document title, not the Revit document);
    `IRevitIdlingScheduler`, which takes `UIApplication`, is in `Revit.Linter.Core`. Their single
    implementation lives in
    `src/Revit.Linter/Infrastructure/Services`, and modules receive them through constructor injection
    instead of starting shell processes, touching the clipboard or subscribing to Revit application events.
- View-model composition between UI modules is limited to the documented points: the five pane views compose
  `RunDiagnosticViewModel` through `ViewLocatorExtension`, and a pane receives the opened-document selector
  through the `IOpenedDocuments` contract of `Revit.Linter.OpenedDocuments`. A presenter consumes another UI
  module only through that module's contracts and shared infrastructure;
  `Revit.Linter.Architecture.Tests` fails when a presenter project references another UI module or uses its
  view-model type outside those points.
- `Infrastructure/` contains implementation details and external adapters. It must not become a second
  public contract surface.
- New project references follow the direction from composition and presentation toward abstractions and
  domain behavior. Do not introduce reference cycles or use a service locator to bypass them.
- Concrete implementations are created by dependency injection at composition boundaries. Runtime-data
  objects may use explicit factories.

## Revit integration

- Revit API access stays behind narrow services or command/event boundaries, so domain and presentation code
  remains testable without a live Revit process.
- The host owns the single subscription to the observed Revit application events (`DocumentCreated`,
  `DocumentOpened`, `DocumentClosing`, `DocumentClosed`, `DocumentChanged`, `DocumentSaved`,
  `FamilyLoadedIntoDocument`, `ViewActivated`) and publishes them through `IRevitEventSource`; interaction
  view models only observe that contract. `RevitApplicationEvents` takes the Revit objects from
  `IRevitContext` and is the only place that adds and removes the handlers, pairing every subscription
  with its removal. A module never subscribes to a Revit application event;
  `Revit.Linter.Architecture.Tests` fails when one does. Two scoped handlers stay outside the adapter:
  `RevitIdlingScheduler` owns `UIApplication.Idling`, and `BatchCheckRunner` subscribes
  `Application.FailuresProcessing` for the documents it opens. When the Revit context starts proxying the
  application events, this adapter is removed and the handlers observe the proxy. The save and synchronize
  events are published as
  `IRevitEventSource.Saving` with the document title, so a presenter can restore document-bound state before
  Revit writes the document without every interaction view model reacting to saves. After a successful save
  under another name, the host publishes `DocumentSaved` on the next idle step, so a pane reads the final
  title and path instead of the transient values of the save event. A feature that opens documents for its
  own work suppresses their document events through `IDocumentEventSuppression`, so the host does not
  publish them as documents the user opened or closed.
- The document-changed handler applies the rollback and diagnostic-probe filter once and then sends the
  added, modified and deleted elements through `IElementChangesSender`, so the subscribers that refresh a
  report see the same change the panes do and no second subscription exists on the hottest Revit event.
- Services that use `RevitAPIUI` (`UIApplication`, `UIDocument`, `UIView`, `Selection`) stay thin adapters
  over logic that depends only on `RevitAPI` or plain data whenever that logic is substantial enough to
  test. A UI-only call must not make document operations, selection rules, state calculation or restoration
  logic unavailable to `Nice3point.TUnit.Revit` tests.
- Work that modifies a document runs in an explicit transaction. UI-triggered asynchronous work enters the
  Revit API through the repository's external-event infrastructure.
- The add-in host is built once per Revit session and does not rebuild its service graph after shutdown;
  background logging probes the live host through `TryGetService` instead of creating one, so a failed
  startup cannot resurrect the container from the shutdown path.
- Version differences are isolated in compatibility extensions or adapters; conditional compilation belongs
  inside those boundaries rather than at call sites.
- Code that needs live Revit objects is tested in `*.RevitTests` with `Nice3point.TUnit.Revit`; headless
  behavior stays in `*.Tests`.

## Presentation

WPF rules are in the [presentation policy](policies/presentation.md); the module inventory is in the
[repository guide](repository.md).

- Presenter modules publish completed, product-level UI facts through `IUserInterfaceActivityStream`; event
  types describe the action and result without naming an observer. Observers such as onboarding translate
  those facts in their own module, and observer failures are isolated by the host stream and never change
  the originating command's result.
- The practical tour owns the starting state of its managed `TOUR001` training diagnostic: tour setup
  refreshes `tour/practical-tour.config.yaml` in the current format with `isActive: false`, and completing
  or opting out removes the managed file. Tour setup writes the managed file only when it is missing or
  outdated, or when the tour starts over; rewriting a current file would reset the selection the tour
  writes into it and would raise a configuration change that discards the report the resumed session
  explains. Step advancement stays purely observational: only observed UI facts move the state machine,
  and resumed tours keep the current selection. Tour rules carry the reserved `Tour` tag and sort above the
  rest of the diagnostics list. The training check is always a configured rule from the managed file, never
  a built-in diagnostic: the tour installs it disabled and removes it with the session, while a built-in
  cannot carry that lifecycle and would keep its state in the user's configuration. A new kind of configured
  rule keeps this working by recording its rule type on every registration and passing the tour source flag
  into the identity, so the new-diagnostic offer still sees a configured rule and the training check keeps
  its `Tour` tag. From the selection step on, the tour narrows the published catalog to that
  check with `IDiagnosticCatalogScope`, so the run, the reports and the list cover the training check
  alone; the scope is session state and ends with the session, leaving the user's own checks and their
  states untouched. A paused session keeps its progress but ends the scope, so the training check is gone
  from the list and the training findings are cleared from the report pane; the run of the training check
  is the session's only checkpoint, so resuming continues at that step and finds fresh findings for the
  remaining tasks. Starting a session also clears any leftover training findings and restores the
  diagnostics pane view — search, filters and sort order — so the training row the first steps point at
  cannot be hidden by earlier work. A step that points at a table column reveals that column for the
  duration of the step through the host and restores the saved visibility afterwards, so the spotlight
  never lands on a hidden header and the user's column choice is never overwritten.
- Onboarding is realized by two presenter modules with one primary responsibility each: the modal one-shot
  welcome wizard and the optional modeless practical tour. The tour publishes its contracts from
  `Revit.Linter.PracticalTourPresenter.Interactions`, so the wizard and the host depend only on the
  `IPracticalTour` contract; each experience has its own host contract implemented by a separate host class.
  The modules, their shared per-user state and their host seams are in the
  [module inventory](repository/modules.md#onboarding); `Revit.Linter.Architecture.Tests` records both
  modules and the wizard's reference to the tour contract.
- A status message inside a pane is an inline alert: `IAlertService` in `Revit.Linter.Presentation` holds the
  message, its `AlertPlacement` and the work of its action buttons and close button, `AlertQueueViewModel`
  shows one alert of a placement at a time, and `SharedThemeResources` draws every alert through
  `LinterAlertTemplate` in the Info, Success, Warning and Error tones. An alert message keeps its lead line
  and at most three cause lines inline; the remaining causes open in a popup from a `+N` expander. A pane shows
  the current alert of its placement above the tool bar with a `1 / N` counter and previous/next arrows; handling the current one
  brings the next. A message raised by any module looks the same and no presenter draws its own banner.
  External configuration changes are alerts of the Diagnostics and Triggers placements with one identity per
  configuration, so only the latest change of that configuration stays in the queue and it shows the date.
- Per-user presentation state is owned by `Revit.Linter.Presentation.State`: `ITableColumnsService` keeps
  the `columns.yml` choice and widths, `ITableStateService` keeps the search, filters and sort in
  `tables.yml`, `SuppressedNotices` implements `ISuppressedNotices` over `suppressedNotices.yml`, and
  `ReportExportSettings` keeps whether a saved report opens at once in `reportExport.yml`. The presenters
  bind to those contracts, and the module has no Revit API dependency.
- A built-in diagnostic that appeared after the user's last start stays disabled: `NewDiagnosticOffer`
  remembers the codes the user has seen, writes `isActive: false` for the new ones before the panes read the
  catalog, marks their rows as new and raises the inline alert that enables them. The first start records the
  catalog of that start and offers nothing, so a fresh installation keeps the product defaults; declining
  the offer keeps the new checks off.
- A built-in check with the `IsPreview` flag is still in development; the reserved `Preview` tag is derived from
  the flag for display and search. The preview mode is a per-user setting:
  `DiagnosticCatalogSnapshotFactory` marks the preview registrations hidden while the mode
  is off, so the list, the run and the reports agree and no preview check runs without the user's consent. A
  preview check added by an update is offered together with the mode when it is off, and behaves like any
  other new check when the mode is already on; the pane only warns about the latter. A check introduced as
  preview is remembered: when it becomes regular and is off, the normal offer returns it, so leaving preview
  never hides it for good.
- An experimental feature is whole new functionality that is still in development, gated by its own per-user
  mode, separate from the preview checks. `PreviewFeaturesMode` in `Revit.Linter.PreviewFeaturesPresenter` stores
  the choice and publishes it through `IPreviewFeaturesMode`; the modeless settings window behind the ribbon
  command switches it. The shared run control reads the mode and shows its batch-check button only while the
  mode is on; the button reaches the feature through the `IPreviewFeatures` contract of the presenter's
  `Interactions` project, so the run presenter never references the preview presentation. `IPreviewFeatures`
  delegates the batch-check window to the `IBatchCheckPresenter` contract of
  `Revit.Linter.BatchCheckPresenter.Interactions`, so the preview presenter never references the batch-check
  implementation either. Closing the settings or the batch window disposes the view model that window
  created. `Revit.Linter.BatchCheckPresenter` owns the batch check of saved family files: it opens each family
  file in memory and closes it without saving in one Revit idle step per file; while a file is open, the
  `IDocumentEventSuppression` counter keeps the host from publishing its document events, so the panes, the
  document selector and a guided session never treat the batch documents as documents the user opened. The
  batch handles the Revit failures of its own documents: it deletes their warnings, and a file that raises an
  error is rolled back and reported as failed, so no failure dialog stops the batch. The window takes family
  files and folders as sources; a folder becomes its distinct `.rfa` files before the run and the file dialog
  stays the standard Windows one.

## Diagnostics and reports

- Diagnostic projects discover or calculate findings. Presenters render and interact with them; providers
  transport or retain report state. These roles remain separate.
- An element diagnostic returns a list of results for one element. Every invalid result becomes its own
  report row with the element as the target, and a valid result reports nothing; a check that finds
  several independent problems returns several results. `DiagnosticFeedbacks` supplies the shared valid
  list, so a clean element allocates nothing.
- A run is described by `DiagnosticRunOptions` (full or incremental: duration logging, report batching
  and recording the run durations the checks pane shows) and measured by `DiagnosticRunMetrics`, which owns
  timings, garbage-collection counters and query-cache statistics. The diagnostic service only decides what
  to run and how to report findings.
- `IDiagnosticService.Collect` runs the same document and element diagnostics but keeps their findings
  instead of publishing them, so a caller that owns the report, such as the batch check of saved documents,
  leaves the panes of the active document untouched. A collected run does not record the durations the checks
  pane shows, because those belong to the active document.
- `IDiagnosticService.CreateRun` returns a stepped run: the caller executes one diagnostic or the element
  collection per step in a Revit API context and can stop between steps. The shared run control uses the steps
  to keep Revit idle between checks, show the progress window and let the user stop after the check that is
  running; a stopped run keeps the findings it already published. The progress window lives on its own
  user-interface thread, so its stop button stays clickable while a slow check runs. A step takes a
  cancellation token; a diagnostic that runs for seconds implements `ICancellableElementDiagnostic` and
  observes the token between its own probes, so the run stops there instead of waiting for the whole check.
  A probe transaction is rolled back, so the host does not publish its document change as an edit and the
  panes and the ignore list do not reload for every probe.
- The element context menu of Revit 2025–2027 is the separate adapter module `Revit.Linter.ElementContextMenu`:
  its contract lives in `Revit.Linter.ElementContextMenu.Interactions`, which owns `IElementContextMenuActions`,
  the fix and ignore entries and the scopes. `Revit.Linter.DiagnosticReportPresenter` implements that contract
  and publishes the unique fixes and ignores of the selected elements; the context menu module depends only on
  the contract. It registers the creator through `IRevitContext`, passes the localized diagnostics title to
  `RegisterContextMenu` because Revit shows that string as the submenu title, adds its fix and ignore groups
  and their scopes, and maps each menu slot to its own external command class, because `CommandMenuItem` passes
  no argument to the command. The registration hands the actions and logger to the command context, so a
  command started by Revit needs no service lookup. A chosen action runs synchronously in the command's Revit
  API context and applies its transaction directly instead of going through `RevitTask`; on Revit 2021–2024
  the module is a no-op.
- `Revit.Linter.SizeTableDiagnostics` keeps the family lookup table checks separate from the general
  document diagnostics. It owns their identities, message resources, filters, the unused-table fix and the
  formula reader, and registers its own provider through `AddSizeTableDiagnostics`; the host composes it
  with the document diagnostics.
- `Revit.Linter.TypeCatalogDiagnostics` keeps the family type catalog checks separate from the general
  element diagnostics in the same way. It owns their identities, message resources, the catalog reader and
  writer and the fixes that move types or parameters between the family and the catalog, and registers its
  own provider through `AddTypeCatalogDiagnostics`; the host composes it with the element diagnostics.
- `Revit.Linter.FragileFamilyParametersDiagnostics` keeps the family parameter probing check separate from
  the general element diagnostics in the same way. It owns its identity, message resources, filters, the
  select-only visualization pipeline and the probing helpers that change and roll back the family, and
  registers its own provider through `AddFragileFamilyParametersDiagnostics`; the host composes it with the
  element diagnostics.
- `Revit.Linter.DiagnosticReportExporting.Core` owns the report export contract and file writing.
  `IDiagnosticReportExportWriter` writes a report to a caller-chosen path, so a script, an editor or CI can
  export without a user interface. `Revit.Linter.DiagnosticReportExporting` adds the interactive path:
  `IDiagnosticReportExportService` suggests a file name and asks for it through `ISaveFileDialogService`,
  then hands the path to the writer. The presenter supplies plain finding data with cultures and labels
  and keeps activity publishing; neither project has a Revit API dependency, so the formats stay
  headless-testable. `ReportExportSettings` in `Revit.Linter.Presentation.State` keeps whether a saved
  report opens at once; `IShellLauncher.OpenReport` opens it, and the Settings window resets the setting
  with the rest of the page.
- `Revit.Linter.ReportMessaging` owns the shared message-template contract and typed message view. Feature
  modules supply data and element-link adapters rather than duplicating parsing or rendering.
- Configuration is validated when it is loaded, not when a diagnostic runs:
  - A module skips an invalid rule, keeps the valid ones, and describes the skipped rules through
    `IDiagnosticConfigurationErrorSource`.
  - The formulas of a configured rule are compiled while the module registers it, so a rule whose formula
    cannot be compiled is skipped and reported with its code and rejected formula text instead of silently
    falling back to an always-valid check at run time. Formula compilation needs the Revit API, unlike the
    schema check, and stays in the module that owns the formulas.
  - File-level problems travel as structured `DiagnosticConfigurationFileProblem` values through
    `IDiagnosticConfigurationProblemSource` and the host localizes them; rule schema problems are formatted
    through `IDiagnosticConfigurationRuleTextFormatter`. Plain descriptions remain available for logs and
    legacy callers, and the application shows all of them once per distinct problem.
  - Rule schema validation stays free of Revit API types, so it is covered by headless tests; Revit-version
    knowledge is passed in from the compatibility boundary.
- Every diagnostic module reads the same `diagnostics.config.yaml` through `IDiagnosticConfigurationService`;
  the file is parsed once per catalog revision and each rule is dispatched by its `type` (`custom`,
  `collision`, `parameter`, `builtIn`). Providers do not watch their own files.
- The effective state of a diagnostic (`isActive`, `severity`, `isHidden`) lives in the configuration file.
  The Diagnostics pane writes it back through `IDiagnosticConfigurationWriter`; the finding menu of the
  report uses `IDiagnosticStateEditor`, which wraps the writer and updates the shared `DiagnosticState`
  only after a successful write, so a failed write keeps the previous state. The writer patches only the
  affected YAML fields so comments and rule order survive. There is no separate override store.
- A session can narrow the published catalog to one check without touching the configuration:
  `IDiagnosticCatalogScope` is session state, and a change republishes the snapshot with the `Scope` change
  origin. The run, the panes and the reports then see the narrowed set, and the report pane keeps its rows
  for that origin because narrowing must not discard findings a guided session explains. Managed session
  checks stay hidden while no session is active, so a paused or finished session leaves nothing of its own
  in the user's list or runs; ending the session therefore needs no restore on disk.
- Diagnoses whose `isHidden` is `true` are absent from the list, the run selection and the reports, and are
  not executed; `isHidden` is stronger than `isActive`. The reset command removes built-in overrides and
  `isHidden` fields but never rewrites the user's own `isActive`/`severity` values.
- A built-in check may change the document only to read a Revit failure, and only when the user opted in:
  - Revit validates a change only when the transaction ends, so the probe commits its transaction and
    reverts the whole change with a `TransactionGroup` rollback; the document keeps its state.
  - The probe reads error failures through a failures preprocessor and clears them before the rollback,
    so no dialog interrupts a run, and it ends both the transaction and the group in `finally`, so a
    failed probe never leaves an open transaction for the checks that follow.
  - A probe is not a document change: the change monitor ignores a rolled-back transaction and any
    transaction named by `DiagnosticProbeTransaction`, so a probe cannot refresh findings or restart the
    run.
  - Such a check is in preview and runs only on an explicit request, because every probe rebuilds the
    geometry and slows the run; the preview mode is the user's opt-in.
- The first rule with a duplicate code and target kind wins; a configured rule never overrides a built-in
  check of the same kind. The conflict is logged, not shown as a configuration error.
- Diagnostics read the transaction cache only through `Revit.Linter.DocumentQueries`:
  - Queries that several modules need (all elements, elements of a class, element types, element geometry)
    are methods of `IDocumentQueryService`, so one query has exactly one key.
  - A module-specific derived value uses `GetOrCreate` with a `DocumentQueryKey` whose query name starts with
    the module name.
  - Every key identifies the document, and the view when the result depends on it; a key never relies on an
    element identifier or a document title alone.
- Diagnostic codes and serialized configuration contracts are stable user-facing identifiers. Change them
  only with an explicit migration or compatibility decision.
- A diagnostic identity carries free-text tags used only to find the diagnostic in the panes and to label it
  in reports; a rule's `tags` list is additive and does not change the file format version.
  - The product adds reserved system tags the user cannot set: `BuiltIn` marks a check that ships with the
    product, `Custom`, `Collision` and `ParameterProject` name the rule's declared `type`, and `Example`,
    `Tour` and `Debug` state where a check came from.
  - The document-kind tags `Project` and `Family` are ordinary tags the product sets on its built-in
    diagnostics; a configured rule declares them itself, because only the rule knows which document kinds it
    applies to.
  - The discipline tags `Shared`, `Systems` and `Architecture` are ordinary tags too. The product sets them on
    a built-in diagnostic from the `SHRD`, `SYST` or `ARCH` prefix of its code; a configured rule declares
    its own spelling, which follows the language of the configuration file.
  - A single prefix-to-tag table in `DiagnosticTags` decides the discipline of every built-in prefix, including
    prefixes that deliberately have none. A guard test fails when a built-in collector uses a prefix without an
    entry, so a new prefix needs an explicit tag-or-none decision instead of silently losing its tag.
  - System tags are trusted and always English, so a rule tag that reuses a reserved name is dropped.
- Diagnostic configuration files carry a single `version` file format envelope around the rule list. Version
  2 is the one-file format with a per-rule `type`; files without it are not read, and a file with a newer
  version than the running product is refused when it is loaded.
- Diagnostic triggers live in `Revit.Linter.DiagnosticTriggers` with the Revit-free trigger format and
  resolution rules in `Revit.Linter.DiagnosticTriggerConfiguration`. `triggers.config.yaml` is a separate optional file with
  `version: 1`, `defaults` and `triggers`; each trigger merges its defaults at load time, compiles its
  `document` formula through `DocumentFilterFactory`, and is skipped with a log warning when it is invalid.
  The host publishes document lifecycle events (`Opened`, `Saved`, `Synchronized` after success, `Closing`)
  through `IDocumentLifecycleOccurrenceSource` on the same event adapter instead of letting modules subscribe to
  Revit events; the event carries the document title and the coordinator resolves the open document by that
  title through `IDocumentProvider` as soon as the event arrives. The saved event is published on the
  idle step after Revit updates the title, so a save under another name carries the new title. The coordinator
  evaluates lifecycle events and local time schedules on the Revit thread through the trigger-specific
  `IRevitIdlingScheduler` and the shared `IDocumentProvider`, so it does not touch the UI assembly; the
  report metadata comes from the shared `IApplicationEnvironment`. Time triggers and snoozed requests use a
  timer that only posts work to the idle scheduler; a
  time occurrence with no active document is deferred until a document opens. A triggered run uses the
  selected-code overload of `IDiagnosticService.Collect`, so it leaves the panes untouched, and writes
  local reports through `IDiagnosticReportExportWriter`; remote reports are rendered in memory by
  `IDiagnosticReportContentRenderer` and posted off the Revit thread through the host seam
  `ITriggerReportTransport`. `IDiagnosticRunGate` keeps triggered runs queued while a manual run or batch
  check is active. Only one confirmation prompt is open per document and lists every trigger waiting for
  confirmation, a timeout closes it and schedules the snooze retry, and closing asks once per document and
  waits for the answer while skipping on-demand checks. A file-level reload error keeps the previous valid triggers active and publishes the problem
  through `ITriggerConfigurationProblemSource`; the feature is gated by the experimental-feature mode.
- A newly created `diagnostics.config.yaml` carries only the normal format header. Installing examples backs up
  an existing, different `examples\diagnostics.config.yaml` to `.bak-<timestamp>` before replacing it; an
  identical file is left untouched. The managed practical-tour file is installed when the tour starts.

## Element highlighting

- `Revit.Linter.ElementAccentor` owns atomic, reversible Revit view and selection operations and the
  transaction, stale-filter and workshare-check helpers shared by visualization and the heat map.
- `Revit.Linter.ElementVisualization` composes those operations into diagnostic visualization pipelines and
  provides the select-only pipeline base for findings that have no model geometry to show.
- `Revit.Linter.ElementHeatmap` owns the findings heat map of the report pane.
- Every visualization session records enough state to restore what it changed. Composite sessions restore
  steps in reverse order.
- Pipeline steps keep the order the configuration declares. The steps that change the document share one
  transaction inside the pipeline's transaction group; a step that needs the view on screen splits the
  pipeline into two, because Revit rejects a change of the active view while the document is modifiable.
  The built-in view-changing pipelines hide scope boxes with the `SetCategoryVisibility` step
  in `hide` mode.
- A built-in finding whose target is a view is visualized by opening that view. The registration gives
  every built-in diagnostic a target-view pipeline; the report presenter offers it only for findings
  whose target is a `View` (a sheet included) and applies it in that view without creating the
  three-dimensional visualization view. A built-in check that later starts reporting views needs no
  visualization of its own, while a configured rule keeps the pipelines it declares.
- The host provides `IVisualizationViewProvider`, a thin `RevitAPIUI` adapter that resolves the active
  document and activates the persistent 3D view from the committed state the pipeline asks for.
  `Revit.Linter.ElementVisualization` owns the document-bound creation and preparation behind
  `IVisualizationViewService`: the view gets fine detail and shaded display, and a template that locks
  either setting no longer fails the visualization. The pipeline itself delegates transactions, step
  dispatch and session bookkeeping to small collaborators, so it only states the run order.
- The report pane builds the findings heat map from its displayed report: `Revit.Linter.Core.Abstractions`
  owns the Revit-free aggregation and the fixed colour table, `Revit.Linter.ElementHeatmap` filters
  the targets to the model elements the visualization view displays, applies the reversible per-element
  overrides so the coloured findings stay opaque, makes every other model element 99% transparent through
  its own reversible override, hides the levels, scope boxes and grids for the duration of the map and hides
  linked models unless a finding targets one of their instances, and the presenter owns the toggle and the
  lifetime of the applied map. Heating a document is a snapshot of the report and is removed by a new run, a
  closed or switched document or a second press of the button, not by a model change.

## Element fixing

- `Revit.Linter.ElementFixing` owns configuration-driven element fix pipeline composition.
- Fix pipelines execute ordered destructive steps inside the transaction supplied by the fix presenter.
- Step implementations remain independent of user-diagnostic configuration parsing and presentation.
- A configured step either deletes its element sets or writes one parameter value per element; the value
  comes from the same formula grammar the diagnostics use and is converted to the parameter storage type by
  `Revit.Linter.ParameterValues`.

## Parameter values

- `Revit.Linter.ParameterValues` owns the mapping between a Revit parameter storage value and the formula
  value model, and the resolution of a configuration parameter identifier.
- A `Double` value crosses the boundary through the unit of its parameter in both directions, so a value a
  formula reads and a fix writes back is the same value; the module never writes a default value when a
  conversion fails.
- The mapping is stateless and Revit-facing: the formula language, the fix pipeline and future diagnostics
  share it instead of repeating `StorageType` switches.

## Element ignoring

- `Revit.Linter.ElementIgnoring` owns the ignore list behind `IIgnoreElementDetector`,
  `IIgnoreElementProvider` and `IIgnoreListManager`; storage details never leave the module.
- Ignores are stored in one `DataStorage` with Extensible Storage per document, one entry per ignored element
  and diagnostic code or per ignored document and code, never as parameters on the elements themselves, so
  any element can be ignored. A document-level entry suppresses every finding of its diagnostic in that
  document.
- The cached ignore state is dropped, never patched, after a write, so checks inside the writing transaction
  and after a rollback both reload the current storage. Missing entries are dropped on every write and on
  settled pane loads, never inside detector runs or change storms an undo may still revert.
- `Revit.Linter.IgnoreListPresenter` shows the ignore list of the active document in its own dockable pane
  and edits it only through `IIgnoreListManager`; it knows nothing about the storage.

## Localization

Language and culture rules, resource ownership, resolution through `LocalizationResourceReader`, the resource
files and their build, and the localization validation are in the
[localization policy](policies/localization.md).

## Logging and failures

Logging — where Serilog is configured, what each level is for, logging a failure once, structured messages,
privacy and the isolation of a failed diagnostic - is defined by the [logging policy](policies/logging.md).

## Packaging, releases and updates

Build units and release mechanics — the separate solutions, the independent updater build unit, the MSI and
its identity, release tags and channels — are defined by the [build and toolchain policy](policies/build.md)
and the [release policy](policies/releases.md).

- Update discovery runs in the separate short-lived `Revit.Linter.Updater` process. Its core has no Revit API
  dependency; the add-in may launch it but must not perform release HTTP requests or create Windows
  notifications itself.
- A Revit start launches the updater in a one-shot startup-check mode that writes the available version and
  release page to a temporary result file. The add-in reads that file and shows a three-button prompt
  (**Close**, **Skip this update**, **Update**); **Update** opens the validated GitHub release page and
  **Skip this update** persists the version in the updater state, so both the Revit prompt and Windows
  notifications stop offering it until a newer stable release exists.
- Only one updater process performs work in a Windows user session. Concurrent manual launches signal the
  active process through named synchronization objects; pending requests are coalesced and reuse an
  already-running release check.
- Release notifications use the self-contained Windows App SDK from the updater process. Notification
  activation is handled directly by the unpackaged executable, without a custom URI protocol. Only validated
  HTTPS release links for the official GitHub repository may be opened.
- An explicit **Download** activation may fetch only the exact versioned MSI asset from the official GitHub
  release. The updater checks the declared size and GitHub-provided SHA-256 digest before moving the
  temporary file into the downloads directory, then reveals it in Explorer without launching it. Automatic
  installer launch remains prohibited until expected-publisher Authenticode verification and Revit process
  coordination are implemented.
- Effective updater configuration is resolved in descending precedence from machine policy, current-user
  policy, user settings, and built-in defaults. Policy storage is read-only to the application and installer;
  normal defaults and user preferences must never be written below a Windows `Policies` key.
