# Changelog

All notable changes to this project are documented in this file.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

Older releases are in the [changelog archive](docs/changelog/archive.md).

## [Unreleased]

## [3.2.0] - 2026-12-06

### Added

- A batch check of family files is the first experimental feature: Revit opens each selected file in memory, checks it, closes it without saving and offers one report at the end. The check takes family folders as well as files, collects their family files before the run with an Include subfolders option, and starts only on request. The new **Settings** window on the ribbon switches the experimental features, and its **Reset to defaults** button restores the choices.
- An exported report opens at once in the application associated with its file type, from the report pane and from the batch check; the setting is on by default and the **Settings** window turns it off.
- A report can be exported to a chosen file without the save-file dialog, so a script, an editor or CI can export the findings.
- The exported HTML diagnostic report is interactive: it has a search box, filters by severity, code, document and tag, sortable columns and collapsible groups by severity, code or document. It also resizes its columns by dragging the border between two headers, and **Reset widths** brings the default widths back; the widths last while the report is open.
- Built-in checks that are added after the user's last start stay off, are marked in the Diagnostics pane as new and are offered once through an inline alert with **Enable** and **Decide later**; **Decide later** hides the offer until the next start, the close button leaves the check off, enabling it in the list answers the offer, and the first start keeps the shipped checks enabled. Preview checks are hidden and do not run while the preview mode is off: the gear button of the Diagnostics pane opens the settings popup that switches the mode, an update that adds preview checks offers to enable it, and a check that becomes regular while it is off is offered like a new check. A diagnostics run with the preview mode on asks first to save or synchronize the model and offers **Don't show again**, which suppresses the question permanently. Pane alerts come in Info, Success, Warning and Error tones, show any number of action buttons and handle them one at a time, with a counter for the rest.
- New built-in checks `DOC004` and `SHRD0044` report one name shared by two parameters. `DOC004` finds project parameters whose definitions differ but whose names match, which happens with two parameter files, and names each definition with its GUID and categories. `SHRD0044` finds a family that adds its own parameter with the same name as a project parameter bound to its category, names the family and counts the bound parameters, once per family rather than once per type or instance. A parameter that is the same shared definition in the family and the project is not a duplicate, and a custom parameter that only repeats a built-in parameter name is not reported.
- New built-in family checks report a type catalog that drifted from its family: `SHRD0046` reports a saved family with 6 or more types beyond the default type, with or without a catalog, and cites the Autodesk advice to use a catalog for such families; `SHRD0047` warns when the family keeps types that its catalog does not list; `SHRD0048` reports a family that stores its own types inside the family and in a catalog at the same time, counting only the types beyond the one Revit cannot delete; `SHRD0049` warns when a catalog does not list a family type parameter, so a type loaded from the catalog keeps the default values for that parameter. Instance, formula, report, read-only and built-in parameters are not required in a catalog. The type that carries the family name, or has a blank name, stands for the family itself and is never counted or reported. The catalog is the `.txt` file next to the `.rfa`, so an unsaved family and a family edited from a project have nothing to check.
- The type catalog checks gain fixes: `SHRD0046` creates a catalog from the family types and removes them from the family, `SHRD0047` adds the missing types to the catalog and removes them from the family, `SHRD0049` adds the missing parameters, and `SHRD0048` moves the types either into the family and deletes the catalog or into the catalog and removes them from the family. Both fixes that remove types ask for confirmation first with the type they keep, and the catalog and values use the Autodesk type catalog format: measurable specs and units from `UnitUtils.GetTypeCatalogStringForSpec/Unit`, `OTHER` for the rest, `1` and `0` for yes/no, `Family : Type` for a family type and the material name for a material. A type that exists in both places keeps the family values when it moves into the family, and the catalog row when it moves into the catalog. The family change is undone with the transaction; the catalog file is not, so the fix asks for confirmation before it rewrites the file.
- New preview built-in check `SHRD0043` probes every parameter that labels a dimension or an array in each family type and reports the invalid ranges and single values of every fragile pair as messages: lengths from 0 to 10 m, angles from -360° to 360°, array counts in whole numbers from 0 to 100. Every change is rolled back, a point exactly at zero is not reported for a length or an angle, and types with equal checked values are probed once and the result is cached until the document changes. The check probes every pair instead of stopping at the first fragile one, and each fragile pair gets its own row. The search still misses a fragile case that needs two parameters to change together and a range narrower than the step between probes, and a pair that runs out of its probe budget is marked as incomplete in the log only, so the search is planned to be reworked; the check runs only on an explicit request, and the report list never repeats it after an edit.
- New built-in check `SHRD0042` reports a Revit or CAD link that shares its workset with model elements and names those elements.
- New built-in check `SHRD0045` reports family parameters that are not shared in a family document: a project schedule and a tag cannot show them, so the message names every such parameter before the family is loaded.
- Lookup tables: `DOC002` now counts only formula references, offers its delete fix only when all formula table names are literal, and asks for confirmation; `DOC005` reports formulas that reference a missing table, whether the table name is written in the formula or comes from a text parameter; `DOC006` reports formulas that reference a missing column, including a table and column that both come from text parameters and are paired per family type; `DOC007` reports a message when a formula's table or column name cannot be determined statically.
- `DOC001` and `DOC003` now offer a fix that asks for the view in a dialog and lists only the views Revit accepts for the starting view or the preview.
- The pause button of the diagnostic panes stops the report list from checking changed elements while the document changes, keeps its state between Revit sessions and resumes updates when pressed again.
- Run diagnostics shows a progress window with the number of finished checks and the check that runs now, keeps its stop button clickable while a slow check runs, stops after the check that is running or at its next safe step when that check supports it, and stops the same way when the model changes; the findings the run already published stay in the report.
- The Diagnostics, Warnings, Fix list and Ignore list tables keep the width the user dragged each column to, the search text, the search switches, the filter choice and the sort order between Revit sessions.
- The configuration menu of a row in the Diagnostics pane gains two actions applied to that one check: **Reset diagnostic to defaults** returns a built-in check to its defaults, and **Delete diagnostic** removes an example or your own rule from its configuration file after confirmation. The tool bar reset returns every built-in check to its defaults and uses a settings-reset icon.
- Every pane with a search box gained two switches, Match case and Whole word, that change how the search compares its text with the code and the message of a row; the tag search still matches a tag exactly. A `#` prefix searches the Diagnostics and Warnings panes by tag, several tags narrow the list, and a click on a tag inserts it into the search.

### Changed

- Built-in diagnostic visualizations now select only the finding target, not its dependencies.
- The Autodesk help references in the array, duplicate-material, render-appearance and workset diagnostic descriptions are clickable, like the type-catalog references; the Russian duplicate-material description marks its English-only Autodesk Support article as English.
- The Diagnostics pane shows, for the active document, how long each check took during the last full run in a new **Last run** column, and finding messages no longer repeat the execution time of a single check.
- The Diagnostics pane marks a new check with a star after its code and a preview check with a flask next to it, both the same size, in place of the **new** and **preview** text badges; a new preview check now carries both marks.
- A diagnostic can be marked as running only on demand: the report no longer re-checks it after every document change, and collision rules wait for an explicit run, so editing a model no longer starts a check that reads the geometry of every pair in its groups.
- The practical-tour training check is always a rule from the managed tour file, never a built-in diagnostic, and the `TOUR` code prefix is reserved: a rule with that prefix in any other configuration file is skipped and reported as a configuration error. The tour shows the search-and-filters task before the configuration-folder task, so the training check is already the only row when the tour points at its document button.
- Use the Autodesk Revit Russian term «вспомогательные линии» for reference lines in the `SHRD0029` check, its report message and its fix.
- Russian user-facing text now calls check results «замечания» instead of «находки» in the report section, the heat map descriptions, the batch check report and the model-changed notice.
- The Diagnostics ribbon tab groups its buttons into the Panes, Getting started and Help panels. Every button has its own icon that follows the Revit light or dark theme, and the icons are drawn in the physical pixels of the current display scale, so small and large buttons stay sharp on a high-DPI screen.
- The `SHRD009` floor sketch check now also runs in Revit 2022.
- The diagnostic code columns sort by the text of the code and by its numbers, so `CSTM2` comes before `CSTM10`.
- The fix for a sheet with several title blocks now asks for confirmation and names the title block it keeps before it deletes the others.
- The unused-family and unused-family-type checks (`SHRD001` and `SHRD002`) run in projects only: in a family document a nested family or a family type is a definition that a project can place or a Family Type parameter can select, and a type catalog keeps the types outside the family file, so no instance does not mean no use.
- The welcome window has a main page with a table of contents: the **Practical tour** and **Load examples** steps are listed with a one-line description and open on a click, and the same list ends with rows that open the quick start, documentation and support pages. The step strip with arrows, the **Next** button, the workflow line, the **Contents** header, the separate caption of the main page, the **Good to know** step and the **Diagnostics** step are gone; the header shows the current step, the footer shows the action of the step, **Start the tour** or **Load examples**, next to a text **Close** link, the disciplines and the ADSK checks stand side by side, and **Back** is an arrow left of the title that returns to the main page.

### Fixed

- Keep family files with the same name apart in the batch check: skip a file that is already open under the selected path, skip a file whose name matches another open Revit document because Revit cannot open two documents with the same name, show the folder for duplicate file names in the list, and add the path to the report rows when two families share a title. The batch also suppresses the Revit warnings raised by its family files, so no warning dialog stops it, and a file that raises a Revit error is rolled back and reported as failed instead of blocking the run.
- The practical tour, the Show/Hide tooltip and the welcome step now name the panes as the interface does: Diagnostic list, Warnings, Fix list and Ignore list, in English and Russian. The report pane is titled **Warnings** in English, matching its Russian title and the practical tour.
- The diagnostics panes stay open across closing the last document and opening the next one: the panes that were open before the close are shown again in the next document.
- Collision rules with `ignoreConnectedElements` no longer fail on electrical models: connected elements are read through `Connector.AllRefs`, which answers for every connector type, instead of `Connector.IsConnected`, which Revit throws for a logical connector, and the `connected` formula definer reads them the same way.
- The tables and their popups keep the theme text colour: the folded message list popup takes the theme foreground explicitly instead of the default black, so on the light theme its text no longer comes out light on the light surface; a row description built before its view joined the table no longer keeps the default black text; and a selected row no longer turns black on the dark theme when the table loses the focus.
- Do not publish the rolled-back document changes of a diagnostic probe as edits, so a long check no longer reloads the ignore list for every probe and no longer floods the log with `Failed to reload the ignore list`.
- Removing an ignore entry, clearing the list in the Ignore list pane or undoing an ignore brings the findings back to the report list without a full run, and redoing the ignore hides them again.
- The report list now checks the changed and created elements themselves: undo and redo bring findings back, new elements appear without a full run, document-level findings refresh instead of duplicating, and a burst of changes is checked once after a short pause in editing.
- The document selector no longer fails when Revit reports no application: it keeps the **All** entry until the application is available.
- Starting the practical tour keeps its view reset for the whole session: a catalog refresh no longer restores the saved sort order and filters, so the training check stays at the top of the Diagnostics pane.
- The report now watches the `.txt` type catalog of every open saved family: editing, creating or deleting that file checks the family's catalog findings again without a full run.

## [3.1.2] - 2026-11-16

### Added

- The diagnostic reports pane gains a findings heat map: the thermometer button colours the elements of the active document in the 3D visualization view, opened with fine detail and a shaded display, by their most severe failed checks, where the hue shows the severity and the brightness the number of checks of that severity that fail. The rest of the model becomes 99% transparent, its lines fading into the background, and levels, scope boxes, grids and untargeted linked models are hidden, so the coloured findings stand out.
- Revit asks at startup when a newer stable release is available: the dialog offers **Close**, **Skip this update** and **Update**. **Skip this update** suppresses the release in both the Revit prompt and Windows notifications until the next stable version, and **Update** opens the GitHub release page.

### Changed

- The collision rules of the installed example configuration are reworked: MEP systems against each other, walls, floors, columns and foundations against each other, furniture against those structures and against itself, and railings against those structures and against themselves. Every rule uses the `Error` severity, and the MEP rule skips connector-joined elements.

### Fixed

- Visualization graphics overrides that use the `SolidFill` pattern no longer fail when the document contains a model solid fill: the drafting solid fill is selected instead of a model fill, so `OverrideElements` and `OverrideFilter` apply.

## [3.1.1] - 2026-11-12

### Added

- Project-parameter checks and per-parameter element fill checks generated from the ADSK Revit 2021 project templates are installed from the welcome window on every supported Revit version: the Examples step appends the checks of the selected disciplines to the installed example configuration in the parameter group spelling of the running version, `PG_*` names on Revit 2021-2023 and `ForgeTypeId` values on Revit 2024-2027, and a fill check reports an empty text parameter as a Message finding until the parameter is filled.
- The new `SHRD0038`, `SHRD0039` and `SHRD0040` material checks report duplicated materials, unused appearance assets and render appearances used in shaded views.
- The diagnostics, findings, fixes and ignore-list tables show or hide their data columns from a toolbar button; the choice is remembered per user across Revit versions and the action buttons stay visible.
- The new built-in `SHRD0041` check reports a graphical view that hides elements with Hide in View, lists every hidden element in the finding as a clickable link and as a dependency, and offers the "Show all hidden elements" fix that unhides every hidden element of that view in one step.

### Changed

- A long list of element names or identifiers in a report message is folded into its first items and a `+N` counter; clicking the counter opens the complete list in a popup, one element per line. Every name in the folded line is quoted, so a name that contains a comma stays readable. Only list values are folded: long scalar text such as a Revit warning description is not shortened, and the search, the sort and the export still use the complete message.
- Built-in findings whose target is a view or a sheet are visualized by opening that view or sheet; the shared 3D visualization view is not created for them.

## [3.1.0] - 2026-11-07

### Added

- Tag built-in diagnostics with their discipline: every built-in check carries the `BuiltIn` tag and its discipline tag (`SHRD`, `SYST` or `ARCH`), and every rule of the installed example configuration carries a discipline tag in the language of the file. The tags are searchable in the diagnostic panes and shown in the reports.
- `SetCategoryVisibility` accepts an optional `mode`: `onlyVisible` (the default) shows the listed categories and hides every other hideable category, `onlyHidden` hides the listed categories and shows the rest, and `show` and `hide` change only the listed categories. The built-in `Cut, show and select` and `Show and select` pipelines use `hide` to keep the Scope Boxes category out of the way.

### Changed

- The practical tour keeps its training check only while a session is active: pausing hides it, clears the training findings and returns the user's own checks, while a resumed session continues at the run checkpoint, reruns the check for fresh findings and keeps the steps before the run completed. Starting a session also restores the diagnostics pane search, filters and sort order.
- Diagnostic visualization applies the configured steps before switching to the visualization view, runs consecutive steps in one transaction, and opens that view with coarse detail and shaded display, so showing a finding regenerates a large model once instead of twice.
- In its default `onlyVisible` mode, `SetCategoryVisibility` now also shows the listed categories: a category that the view hid before the visualization becomes visible and is hidden again on rollback, instead of staying hidden.

### Fixed

- The row button columns of the Diagnostics, Diagnostic reports and Ignore list panes keep a fixed width, so a row icon is no longer clipped when the table layout is recalculated.
- Applying a visualization no longer fails when its view still has a temporary hide/isolate state, for example after undoing a restored visualization; the tool replaces that state and writes a warning to the application log.

## [3.0.5] - 2026-11-04

### Added

- Check that a Revit link is pinned: the new `SHRD0037` element diagnostic reports an unpinned link instance in a project, offers the `Pin Revit link` fix and a visualization that shows and selects the link. An unloaded link is not reported: its instances stay in the model, but there is no content to move until the link is reloaded, and the run after reloading reports the pin state again.
- Check that walls are single-layer: the new `ARCH005` element diagnostic reports a wall whose wall type carries a compound structure with more than one layer, and offers a visualization that shows and selects the wall. A wall type whose compound structure cannot be read is not reported. The check does not run in family documents.

## [3.0.4] - 2026-11-03

### Added

- Check that levels and grids are pinned: the built-in `SHRD0035` project diagnostic reports an unpinned level and `SHRD0036` reports an unpinned grid. Each has a fix that pins the element, the level finding offers a select visualization and the grid finding shows and selects the grid, and a multi-segment grid is reported once for the whole chain instead of once per segment. The checks do not run in family documents.
- Write parameter values from a configured fix: the new `SetParameter` fix pipeline step evaluates a value formula in the element grammar for every element selected through the step's `elementSets` and writes the result to the named parameter. The parameter is identified by a `BuiltInParameter` name, a shared parameter GUID or the display name; the result is converted to the parameter storage type — a number is written in the project unit of the parameter, an integer is rounded away from zero, a yes/no parameter accepts a boolean, and an `ElementId` must exist in the same document. A pipeline may contain several `SetParameter` steps, `Delete` remains the terminal final step, a value that cannot be converted leaves the parameter unchanged and fails the fix, and the value formula is compiled once when the rule is registered; writing a type parameter logs a warning because every instance of that type changes.
- The shipped English and Russian example configurations installed by the welcome wizard demonstrate the parameter fix: the `CSTM001` element check carries a configured fix that fills the empty Comments parameter, so its finding disappears on the next run.

### Fixed

- A configured rule is no longer dropped when one of its fix or visualization pipelines is invalid: the invalid pipeline is skipped and the configuration error names the rule, the pipeline and the reason, while the diagnostic stays registered with its other pipelines. Previously one invalid pipeline removed the whole rule.

## [3.0.3] - 2026-11-01

### Fixed

- Touching elements are no longer reported as collisions: Revit rejects the Boolean intersection of solids whose faces or edges coincide — a curtain wall abutting a wall, two walls meeting end to end — and the rejected pair is now left unverified instead of being counted as a clash. A target whose only overlaps are unverified is reported with its own message that lists the pairs to review, the rule message applies to verified collisions only, linked candidates are classified the same way, and the rejection is logged once per pair.
- Undoing the visualization view no longer breaks the feature with `Failed to restore the previous visualization state`. A restore session whose Revit objects were deleted or undone now counts as restored and is dropped with one warning instead of being retried forever, a closed view only skips the zoom, showing elements works from the captured view id, and an explicit visualization request is no longer blocked by a previous one that cannot be restored.
- The date and time column of the diagnostic and fix reports keeps the row age current while the pane stays open instead of freezing the text from the moment the cell was first bound.

## [3.0.2] - 2026-10-27

### Added

- Show the installed product version in the header of the welcome wizard, next to the step counter, in English and Russian.

### Changed

- Compile the formulas of every configured diagnostic when the configuration is loaded. A rule whose `takeDocument`, `take`, `andTake`, `groupBy` or `check` formula cannot be compiled is skipped, and the configuration notification names the rule code and the rejected formula; the other rules stay in use. Previously only a warning reached the application log and the affected stage silently used a fallback.

### Fixed

- `if(...)` expressions and boolean parameter values are accepted in `check`, `takeDocument` and the project-parameter `take`; a conditional no longer falls back to an always-valid check and silently reports no findings.
- The search box height leaves room for descenders, so characters such as `y` are no longer clipped.

## [3.0.0] - 2026-10-25

### Added

- Check the model with Revit's own health rules: the built-in Revit Performance Adviser rules run as the `RVT002` document diagnostic for projects and families.
- Add built-in checks for families and model hygiene: reference planes and lines without locked dimensions (`SHRD0024`, `SHRD0029`), unfilled family parameters (`SHRD0025`), duplicate family types and symbols (`SHRD0026`, `SHRD0028`), group presence (`SHRD0027`) and purgeable elements (`RVT003`), with select and show visualizations and safe delete fixes where possible.
- Add array checks: associated arrays (`SHRD0031`), excessive member counts in linear (`SHRD0032`) and radial (`SHRD0034`) arrays, and arrays driven by a family parameter (`SHRD0033`), with visualizations, a delete fix and an unbind fix.
- Add document checks for unused family size tables (`DOC002`) and a missing preview view (`DOC003`), including a fix that sets the active view as the preview. The applicable built-in checks now also run in family documents.
- Give every diagnostic tags: the diagnostics and report panes show a clickable **Tags** column, search and report exports use it, and a rule accepts an optional `tags` list. The product adds trusted system tags (`BuiltIn`, `Example`, `Tour`, `Debug` and the rule type) that a rule cannot set.
- Store ignores inside the model: element and document ignores live in one Extensible Storage data storage and are skipped before a run visits elements. Ignore from a report row, in bulk or for the whole document; the new **Ignore list** pane lists, removes and clears the entries, and a document-level entry suppresses every finding of that diagnostic in that document.
- Check loaded Revit links in collision rules: with `includeLinks: true` linked elements take part in the collision with their own spatial indexes and conformal transforms, and a linked hit names its element as `Name [Link]`. New rule flags exclude MEP-connected elements (`ignoreConnectedElements`) and parent/nested pairs of one family tree (`ignoreNestedFamilies`).
- Support negated filter leaves in formulas, for example `!category(...)`, through inverted native filter overloads.
- Add visualization pipeline steps for detail level, display style and category visibility.
- Open the rule configuration from the diagnostics pane with **Open With**, reveal it in Explorer or open it in Notepad, reset persisted check settings behind a confirmation, open a module's documentation from its rows and mark debug configurations with a debug badge.
- Offer element, bulk and document ignore actions on report rows with applied notifications, and mark the active visualization on report rows and menus.
- Restart the practical tour after completion or opt-out, keep a restored tour pane hidden without an active session, install, refresh and remove the managed `TOUR001` configuration with the session, and polish the spotlight pulse, button glow and halo.
- Report the actual example installation outcome in the welcome wizard — created, left untouched, or replaced with a backup — and offer the examples step again once per Revit version (wizard content version 4).

### Changed

- **Breaking:** configuration moved to one `diagnostics.config.yaml` per Revit version in file format version 2, with a per-rule `type` (`custom`, `collision`, `parameter`, `builtIn`), sparse built-in overrides and `isHidden` in the same file. The split `config.yaml`, `collision.config.yaml` and `parameter-element.config.yaml` files and the per-user diagnostic settings are no longer read. On startup the product moves those legacy files, their `examples` and `debug` copies, into a `legacy` folder of every Revit version folder without deleting anything, refreshes the managed practical-tour file, and shows one warning per product version with a link to the migration guide. Rules, switches and ignores are migrated by hand; the migration support is kept through the 3.x line and removed in 4.0.0 once the removal gate in the migration registry is met.
- **Breaking:** ignores are no longer stored in the `Linter_Ignored` and `Linter_IgnoredType` project parameters but in the model itself, so findings ignored by an older version appear again until they are ignored in the **Ignore list** pane.
- **Breaking:** the Revit-warning check code `RVT` is now `RVT001`; update `builtIn` overrides and configured rules that use the old code.
- One per-user MSI ships builds for Revit 2021, 2022, 2023, 2024, 2025, 2026 and 2027 and preselects the versions installed on the computer.
- Report configuration problems once per distinct problem with localized messages, including a configuration file written by a newer product version and rules skipped by validation.
- Refresh the English and Russian example configurations for the one-file format: 20 rules (6 custom, 11 collision and 3 parameter), with collision link, connected-element and nested-family flags, the array checks and the tags field; the welcome wizard installs the same files.
- Speed up diagnostic runs further: share collectors and lookup maps through the document queries, cache family-symbol signatures, level elevations and dimension-reference maps per run, and reduce per-element and cold-start allocations. Bulk check actions write the configuration file in one pass instead of once per rule.
- Document the one-file configuration format and its migration in both languages, add the built-in check and visualization pipeline references, and refresh the manual checklists.

### Fixed

- The practical tour no longer completes the selection step when other diagnostics were enabled before it, and an identical example configuration is no longer rewritten with another backup.
- Stacked dialogs are owned by the active window, and their default and close buttons pass real boolean results.
- Report rows whose target element was deleted or undone stay visible as stale rows without fixes or visualizations instead of failing.
- `Double` parameters are now converted with the parameter's own unit instead of the length unit.

