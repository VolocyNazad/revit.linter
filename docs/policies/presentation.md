# Presentation policy

Paths mentioned in this policy are relative to the repository root unless a Markdown link specifies otherwise.

Read when: adding or changing a WPF view, view model or design-time data, or adding a fix that asks for confirmation.

The presenter module inventory and project contents belong to the [repository guide](../repository.md);
the stable module boundaries and the decisions behind them belong to
[architecture decisions](../architecture.md).

## Views and view models

- Keep views to layout and view-only display. State and commands belong to view models; application
  and diagnostic behavior to services.
- Do not hold application state or business logic in WPF code-behind.
- Wrap every WPF command method, together with its attributes and XML documentation, in a
  `#region [CommandName] Command - <description>` region closed by `#endregion`; keep helpers and state
  outside the region.
- Prefer bindings, commands, converters, behaviors and `DynamicResource` over event handlers.
- Reserve code-behind for view mechanics with no practical declarative equivalent.
- Put reusable mechanics in `Microsoft.Xaml.Behaviors.Wpf` behaviors; mechanics intimate to one view
  may remain local to it.
- Do not repeat in code-behind a base type that the XAML declares.
- Declare a dependency property through the `VolocyNazad.Wpf.DependencyPropertyGenerator` package:
  `[GenerateDependencyProperty<T>]` on a control or behavior, or `[GenerateAttachedDependencyProperty<T>]`
  on the static class that exposes an attached property. The attribute carries the default value, the
  metadata options, the browsable-for type and the XML documentation; the generator emits the
  registration, the CLR property or the `Get`/`Set` accessors and the callback wiring. Name a change
  callback `On<Name>Changed` with the WPF signature
  `(DependencyObject, DependencyPropertyChangedEventArgs)`, or implement the generated `On<Name>Changed`
  partial hook; a method under that name with no supported signature fails the build. The source
  generator runs during markup compilation too, so a control referenced by XAML in the same project
  declares its dependency properties through it as well. Keep hand-written only what the generator
  cannot express: `AddOwner`, `OverrideMetadata`, private properties that only hold state for another
  property and an `OnPropertyChanged` override.

## Fix confirmation

- A fix asks for confirmation when the finding and the fix name do not tell the user what will
  change: the fix creates, changes or deletes a file outside the document, or it makes a choice the
  name does not describe, such as keeping one of several equal elements.
- The dialog states what will change and, when the fix chooses, which element stays; declining
  changes nothing.
- Revit Undo restores the document, not a file, so the dialog says that a file change stays.
- An opaque element fix implements `IElementFixConfirmation`; an opaque document fix implements
  `IDocumentFixConfirmation`. A warning whose text depends on the finding also implements
  `IElementFixConfirmationDetails`, which names the elements the fix keeps or deletes.
- The report asks once for a fix-all run, not once per finding.
- A fix whose name and finding already tell the user what it changes needs no dialog.

## Composition and navigation

- Use `ViewLocatorExtension` from `Revit.Linter.Presentation` only at the composition boundaries of UI
  modules. It resolves an embedded view from dependency injection by view-model type; it is not a
  general service locator.
- Keep view-model composition between UI modules to the documented points: the four pane views
  compose `RunDiagnosticViewModel`; a pane receives the opened-document selector through the
  `IOpenedDocuments` contract of `Revit.Linter.OpenedDocuments`.
- A presenter consumes another UI module only through that module's contracts and shared
  infrastructure.
- `Revit.Linter.Architecture.Tests` fails when a presenter project references another UI module or
  uses that module's view-model type outside these points. Treat a failure as a design error: a new
  allowed composition point is an architectural decision to record in
  [architecture decisions](../architecture.md).

## Shared presentation infrastructure

- Keep the shared view-model bases and binding helper in `Revit.Linter.Presentation`; do not copy
  them into a presenter module: `InitializableObservableObject` provides the initialize and
  deinitialize commands, `RevitInteractionViewModel` observes host-published `IRevitEventSource`
  events and reports them as `RevitEventType`, `SearchPaneViewModel` exposes the shared search text,
  switches and history of a table pane, and `BindingProxy` carries a data context into WPF objects
  outside the visual tree.
- Do not duplicate the row and collection plumbing shared by the report and list panes:
  `ReportRowViewModel` owns the row state of the diagnostic and fix reports,
  `ReportPaneViewModel<TRow>` owns their document filter, row age clock and saved-document rename, and
  `FilteredRowCollection` owns the collection-view, sort and filter plumbing of the list panes.
- Show a status message inside a pane through `IAlertService` and `LinterAlertTemplate`; do not add a one-off
  banner or message panel. The service owns the placement and the actions and close behavior, and the template
  owns the Info, Success, Warning and Error tones.
- When several presenter modules would repeat infrastructure, move it into
  `Revit.Linter.Presentation` instead of keeping a copy per module.

## Design-time data

- Make every WPF view, window and dialog render representative content in the XAML designer.
- Keep design-time data in the owning presenter project's `DesignData/` folder as a class named after
  the view without its `View` suffix plus `DesignData` (`DiagnosticListView` becomes
  `DiagnosticListDesignData`), which is the name `ViewLocatorExtension` resolves; its instance
  properties mirror every binding path of the view, including item templates, converters and
  behaviors, with sample values and no-op commands.
- Keep the sample of a shared view-model type in `Revit.Linter.Presentation/DesignData` next to that
  view model instead of copying it into every presenter that shows the type.
- Declare on the view root a `d:DataContext` that is a `d:DesignInstance` of that class with
  `IsDesignTimeCreatable=True`.
- Provide sample rows to item templates through the collection the design data exposes.
- Read localized text through `LocalizationResourceReader` with the same resource base name the view
  model uses; do not copy literals into the design class.
- Give a view composed through `ViewLocatorExtension` its sub-view's own design data at design time.
- Change the design data together with any binding change. An empty field, an unresolved binding or a
  designer exception is a defect.
- For a step-driven or mode-driven view, preview one representative state.
- A view, window or dialog whose runtime constructor needs application services also exposes a public
  parameterless designer constructor that only loads its XAML; runtime composition keeps the service
  constructor.
- Design data exists for the XAML designer, not for runtime.
- `Revit.Linter.Architecture.Tests` fails when a view has no designer data context, a design data class
  does not follow the name above, a binding path has no design data member, or design data reads a
  localization key its resource file does not declare.

## Styles, theme and resources

- Treat `SharedThemeResources` of `Revit.Linter.ThemeManaging` as the single resource dictionary for
  the palette and every control style and template. Merge it into each root view; do not declare
  colors or restyle controls locally.
- Use only the `Linter*` keys in a view, take the font and the colors from the `LinterViewRoot` style
  set on the root element, and do not reference third-party style keys or repeat sizes and paddings
  that a shared style defines.
- Keep colors only in `LightPalette` and `DarkPalette`, which declare the same `Linter*Brush` keys;
  reference them only through `DynamicResource`.
- Let `IThemeService` call `SharedThemeResources.ApplyTheme` for registered element trees when the
  Revit theme changes; do not switch palettes anywhere else.
- Keep in `Controls` only what the styles need beyond WPF: `PathIcon` with its `IconKind` outlines,
  `Hint.Text` for the text shown in an empty text box, `SearchTextBox` for the search box whose style
  owns the recent-search popup and the two search switches, `ColumnsMenu` for the column chooser
  whose style owns the button and the popup, `DocumentSelector` for the open-document radio list
  whose style supplies its display member and selected value path, and `FindingCodeText` for the
  finding code cell whose obsolete and severity cues read the control's own properties. Give a control
  in `Controls` the data and texts it shows through dependency properties and bind its template with
  `RelativeSource TemplatedParent`; do not read pane view-model properties by name from the shared
  resource dictionary. The search history itself stays in the view model and reaches the control
  through its `History` property, the switches reach it through
  `MatchCase` and `MatchWholeWord`, and their tooltip texts through `MatchCaseText`,
  `MatchCaseDescription`, `MatchWholeWordText` and `MatchWholeWordDescription`, so the suggestions use
  the same matching rule as the table.
- Reference the dictionaries as XAML-compiled classes by type rather than by pack URI.
- Declare a style specific to one view in that view, based on a shared style; do not add a separate
  control library.

## Help and documentation helpers

- Give a pane control a ribbon-like tooltip through the `HelpToolTip` attached properties (title,
  description, note) in `Revit.Linter.Behaviors`.
- Set the inherited `HelpCommand` once on the root of a view; it executes when F1 is pressed while a
  tooltip is open.
- Name a Wiki page through `DocumentationPage` by its English and Russian page names; it builds the
  address from the current UI culture.
- Rename a Wiki page and the code that refers to it in the same change.
- Open pages from view models through `IDocumentationLauncher`, implemented by the add-in host.

Localized text follows the [localization policy](localization.md); help text and the Wiki pages it
opens follow the [documentation policy](documentation.md).

The rest of the contributor workflow is defined by the [development policy](development.md).
