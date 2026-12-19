# Changelog

All notable changes to this project are documented in this file.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

Older releases are in the [changelog archive](docs/changelog/archive.md).

## [Unreleased]

## [3.5.0] - 2026-12-19

### Added

- The architecture example now checks walls, floors, columns and foundations against each other, and the structure example rule `CLSN301` also checks stairs and beams.
- Show the fixes and per-check ignores available for the selected elements in the **Diagnostics** submenu of the Revit context menu on Revit 2025–2027; each entry offers the **All**, **In active view** and **Selected** scopes.
- Each of the four table panes has a **Reset table settings** button on its toolbar that clears the search text and switches, re-enables the filters, restores the default sort order, shows every column and returns the default column widths; the reset is saved for the next start, while the selected document and the recent searches stay as they are.
- The search box in every table now remembers the last 10 applied searches per table and offers them below the box, filtered by the typed text under the **Aa** and **ab|** switches; pick one with the mouse, the arrow keys and **Enter**.

### Changed

- Collision checks cache the identifiers of each placed family tree, so models with many nested family instances and connected elements are checked faster.

### Fixed

- Dialogs and windows opened over Revit are centered on the monitor that shows Revit instead of using the window's restored bounds.

## [3.4.0] - 2026-12-16

### Added

- Change the check that produced a finding from its menu: enable or disable it, set its severity, open its YAML rule and reset a built-in check to its defaults. The change is saved in the configuration file for every document, and a severity change appears at once on the findings already in the report.
- Apply a fix or ignore to findings in a chosen scope from the finding menu: visible rows, selected rows, selected elements in the active document, in the active view, or all elements of the check in the document. A scope with no matching findings reports it and changes nothing.

### Changed

- Collision diagnostics run faster and use much less memory on large models: elements without solids are skipped, and redundant geometry and pair-cache work is avoided.

### Fixed

- The installer shows the Apache 2.0 license text instead of a placeholder agreement.

## [3.3.0] - 2026-12-13

### Changed

- A diagnostic visualization now stays applied while you edit or draw in the model and switch views or documents, and the eye returns to its view. The app restores the visualization before saving or synchronizing, so its colours and temporary filter do not reach the file or the central model. Every show starts from a reference state (no view template, fine detail, shaded display, no section box, all categories and their subcategories visible, and no view filters) and then applies its own steps. Hiding a visualization returns the view to that state and restores all step changes in one transaction. Undo clears the eye when it reverts the view changes but leaves an edit applied, a view another user owns stops the show with the owner in the log, and a restore that Revit refuses no longer blocks later visualizations.
- The findings heat map paints the model background with category graphic overrides and one temporary selection filter for MEP elements, and the findings with one temporary selection filter per colour group, so it applies and clears faster in large models. It starts from the visualization reference state, shows the surfaces of a coloured element, fades the lines of MEP elements to the background colour and hides the MEP subcategories that draw centre lines, contours and rise and drop symbols. Linked models, analytical and annotation categories are hidden, and piping, duct and MEP-zone systems are skipped because they have no model geometry and would draw their system lines over the colours.
- The progress window now shows how many elements a long element check has visited, so a collision run no longer looks frozen.
- The MEP collision example now shows duct, pipe and fabrication insulation and lining categories in its **Cut and inspect** visualization.

### Fixed

- Collision rules compare element bounding boxes in model coordinates, so a rotated element neither adds candidates that cannot collide nor hides a collision that exists, and a long check no longer reads every candidate's bounding box through the cache.
- Collision rules with both `ignoreConnectedElements` and `ignoreNestedFamilies` now skip the nested families of a connected element and their insulation, while an element connected to a connected element is still checked.
- The Warnings pane does less work on large reports: rows are recycled while scrolling, bulk row changes arrive as one update, and row menus load on demand. It offers its severity and state filters from the start and shows the findings of a run as they arrive. The document selector keeps the selected document when it is saved under another name, updates the shown title, and leaves the findings and fix rows in their lists.
- A run stopped during its last diagnostic no longer reports itself as completed, so the log shows a stopped run instead of a successful one.

## [3.2.3] - 2026-12-09

### Changed

- The tables of the Diagnostic list, Warnings, Fix list and Ignore list keep the width you dragged a column to and scroll horizontally when the columns no longer fit, instead of squeezing that column to make room.

### Fixed

- Collision rules with `ignoreConnectedElements` now skip the insulation and lining of connected elements, and an insulation or lining element is never checked against its host or another insulation or lining on the same host, so a joint covered by insulation no longer reports a collision.

## [3.2.2] - 2026-12-08

### Fixed

- Show a message instead of closing Revit when a diagnostic visualization fails, and create the visualization view without a default view template that locks its detail level or display style.

## [3.2.1] - 2026-12-06

### Fixed

- The MSI is built with the .NET framework the repository selects instead of the newest one found on the build machine, so the installer is created and this release ships. It carries every change of [3.2.0](#320---2026-12-06).

## [3.2.0] - 2026-12-06

### Added

- The batch check of family files is the first experimental feature. It opens every selected file in memory, checks it, closes it without saving and shows one report at the end. It takes folders as well as files and has an **Include subfolders** option; the window collects the files first, so the run starts only when you ask for one. It keeps family files with the same name apart: it skips a file that is already open under the selected path and a file whose name matches another open Revit document, because Revit cannot open two documents with the same name. The list shows the folder when two files share a name, and a report row carries the path when two families share a title. Revit warnings raised by the family files are suppressed, and a file that raises a Revit error is rolled back and reported as failed without stopping the run. The new **Settings** window on the ribbon switches the experimental features, and **Reset to defaults** returns its choices to the default values.
- You can export a report straight to the file you choose, without the **Save as** dialog, so a script or a CI job can export findings. The exported report opens at once in the program that Windows uses for the file type, whether you export from the Warnings pane or from the batch check. The **Open report after export** setting is on by default, and the **Settings** window turns it off.
- The HTML report you export is interactive: it has a search box, filters by severity, code, document and tag, sortable columns and collapsible groups by severity, code or document. Drag the border between two headers to change a column width, and press **Reset widths** to bring the default widths back.
- A built-in check that arrives with an update stays off until you enable it. The Diagnostic list marks it with a star after its code, and an alert offers **Enable** and **Decide later**. **Decide later** brings the offer back on the next start, the close button leaves the check off, and enabling the check in the list answers the offer. A fresh installation keeps the shipped checks enabled. Alerts come in four tones: info, success, warning and error; they can carry any number of buttons, and when several wait in one pane, it shows the first and a counter for the rest.
- Preview checks stay hidden and do not run while the preview-check mode is off. The gear button of the Diagnostic list opens its settings, where **Preview checks** switches the mode; this is a separate switch from the experimental features in the **Settings** window. An update that adds preview checks offers to turn the mode on, and a check that stops being a preview while the mode is off is offered like a new check. A preview check carries a flask icon next to its code, and a check that is both new and in preview carries both marks. Before a run that includes preview checks, a warning reminds you that they are still in development and asks you to save or synchronize the model first; **Don't show again** hides that warning.
- Two new built-in checks report one name shared by two parameters. `DOC004` finds project parameters with different definitions and the same name, which two shared parameter files can produce, and reports the repeated name, counts the definitions and lists the categories bound to more than one of them. `SHRD0044` finds a family parameter that repeats the name of a project parameter bound to its category, counts the parameters that share the name and reports once per family. A parameter that is the same shared definition in the family and in the project is not a duplicate, and a custom parameter that only repeats a built-in parameter name is not reported.
- Four new built-in family checks look at how a family and its type catalog split the types. `SHRD0046` reports a saved family that keeps six or more types of its own besides the default type, and advises a type catalog for such a family. `SHRD0047` reports types kept in the family that the catalog does not list. `SHRD0048` reports a family that keeps its types both inside the family and in a catalog, counting only the types beyond the default one. `SHRD0049` reports a catalog that does not list a family type parameter, because a type loaded from the catalog keeps the default values there. Instance, reporting, formula, read-only and built-in parameters are not required in a catalog. The type that carries the family name, or has a blank name, stands for the family itself and is never counted. The catalog is the `.txt` file next to the `.rfa`, so an unsaved family and a family edited from a project have nothing to compare. The Warnings pane watches that file: editing, creating or deleting it checks the family's catalog findings again without running every check.
- The type catalog checks now have fixes. `SHRD0046` creates a catalog from the family types and removes them from the family; `SHRD0047` adds the missing types to the catalog; `SHRD0049` adds the missing parameters; `SHRD0048` moves the types into the family and deletes the catalog, or into the catalog and removes them from the family. The fixes that remove types ask for confirmation first and name the type they keep; every fix that writes to the catalog file asks for confirmation too, because Revit undo does not restore it. The catalog follows the Autodesk type catalog format: `OTHER` for a value without a unit, `1` and `0` for yes and no, `Family : Type` for a family type and the material name for a material. A type that exists in both places keeps the family values when it moves into the family and the catalog values when it moves into the catalog.
- New preview check `SHRD0043` tries every value of a parameter that labels a dimension or an array in each family type and reports the values that break the family, as an invalid range or a single value, with lengths from 0 to 10 m, angles from -360° to 360° and array counts in whole numbers from 0 to 100. Every change is rolled back, and a value exactly at zero is not reported for a length or an angle. Types with equal values are tried once and the result is kept until the document changes, and each broken parameter gets its own finding. The check still misses a case that needs two parameters changed together and a range narrower than the step it tries; when it runs out of attempts, the result is marked as incomplete in the log only.
- New built-in check `SHRD0042` reports a Revit or CAD link that shares its workset with model elements and names those elements.
- New built-in check `SHRD0045` reports family parameters that are not shared in a family document. A project schedule and a tag cannot show them, so the message names every such parameter before the family is loaded.
- Three new lookup table checks report a formula that cannot find its table. `DOC005` reports a missing table, whether the name is written in the formula or comes from a text parameter; `DOC006` reports a missing column, including a table and column that both come from text parameters and are paired for each family type; `DOC007` reports a table or column name the check cannot read.
- `DOC001` and `DOC003` now offer a fix that asks for the view in a dialog and lists only the views Revit accepts for a starting view or a preview view.
- The pause button of the panes stops the live check of changed elements while you edit the document. It keeps its state between Revit sessions and resumes the updates when pressed again.
- **Run diagnostics** shows a progress window with the number of finished checks and the check that runs now. Its stop button stays clickable while a slow check runs: the run stops after the check that is running, or at its next safe step when that check supports it, and also when the model changes. The findings the run already published stay in the Warnings pane.
- The tables of the Diagnostic list, Warnings, Fix list and Ignore list keep their state between Revit sessions: the width you dragged each column to, the search text, the **Match case** and **Whole word** switches, the filter choice and the sort order.
- The document button of a row in the Diagnostic list gains two actions for that one check. **Reset diagnostic to defaults** returns a built-in check to its default values, and **Delete diagnostic** removes an example or your own rule from its configuration file after confirmation. The reset button on the tool bar returns every built-in check to its defaults and now uses a settings-reset icon.
- Every pane with a search box gains **Match case** and **Whole word**, which change how the search compares its text with the code and the message of a row; the tag search still matches a tag exactly. A `#` prefix searches the Diagnostic list and Warnings panes by tag: several tags narrow the list, and a click on a tag inserts it into the search.

### Changed

- Built-in visualizations now select only the element a finding is about, not its dependencies.
- The Autodesk help links in the descriptions of the array (`SHRD0031`-`SHRD0034`), duplicate material (`SHRD0038`) and render appearance (`SHRD0040`) checks are now clickable. The Russian duplicate material description marks its English-only Autodesk Support article as English.
- `DOC002` now considers only the references that formulas make and offers its delete fix only when every table name in the formula is written out, after confirmation.
- The Diagnostic list shows how long each check took during the last full run in a new **Last run** column, and a finding message no longer repeats the execution time of its check.
- Collision rules now run only when you ask for a run: the Warnings pane no longer re-checks them after every document change, so editing a model no longer starts a check that reads the geometry of every pair in its groups.
- The `TOUR` code prefix is reserved for the practical tour: a rule with that prefix in any other configuration file is skipped and reported as a configuration error.
- The practical tour shows the search-and-filters task before the configuration-folder task, so the training check is already the only row when the tour points at its document button.
- The Russian text uses the Autodesk term «вспомогательные линии» for reference lines in the `SHRD0029` check, its report message and its fix.
- The Russian text calls check results «замечания» instead of «находки» in finding messages, the heat map descriptions, the batch check report and the model-changed notice.
- The Diagnostics ribbon tab groups its buttons into the Panes, Getting started and Help panels. Every button has its own icon, which follows the Revit light or dark theme, and the icons are drawn for the current display scale, so small and large buttons stay sharp on a high-DPI screen.
- The `SHRD009` floor sketch check now also runs in Revit 2022.
- The code columns now sort by the number in the code, so `CSTM2` comes before `CSTM10`.
- The fix for a sheet with several title blocks now asks for confirmation and names the title block it keeps before it deletes the others.
- The unused-family and unused-family-type checks (`SHRD001` and `SHRD002`) run in projects only. In a family document a nested family or a family type is a definition that a project can place or a Family Type parameter can select, and a type catalog keeps the types outside the family file, so a type without an instance can still be in use.
- The welcome window opens with a main page: the **Practical tour** and **Load examples** steps are listed with a one-line description, and the quick start, documentation and support pages follow them. Every row opens on a click. The step strip, the **Next** button, the workflow line, the **Contents** header, the caption of the main page, the **Good to know** step and the **Diagnostics** step are gone. The header shows the current step, the footer holds the action of the step, **Start the tour** or **Load examples**, next to a text **Close** link, and **Back** is an arrow left of the title that returns to the main page. The disciplines and the ADSK checks stand side by side.

### Fixed

- The practical tour, the Show/Hide tooltip and the welcome step now name the panes as the interface does: Diagnostic list, Warnings, Fix list and Ignore list, in English and Russian. The English title of the findings pane changed from **Error list** to **Warnings**, so the English and Russian titles now agree.
- The panes stay open even when every document closes: the panes that were open before the close come back with the next document.
- Collision rules with `ignoreConnectedElements` now work on electrical models too: a connected element is now read through all of its connectors, including a logical connector that the previous call could not read, and the `connected` formula reads it the same way.
- Report messages and diagnostic descriptions are left-aligned: the width of a space stays fixed when a column changes width.
- Tables and their popups keep the theme text colour. The folded message list popup now uses the text colour of the theme, so on the light theme the text keeps its contrast against the light surface. A row description built before its view joined the table no longer keeps the default black text. A selected row no longer turns black on the dark theme when the table loses the focus.
- Removing an ignore entry, clearing the Ignore list or undoing an ignore brings the findings back to the Warnings pane without running every check, and redoing the ignore hides them again.
- The Warnings pane now checks the elements that changed or appeared: undo and redo bring findings back, new elements show up without running every check, document-level findings refresh instead of duplicating, and a burst of changes is checked once after a short pause in editing.
- Installing the examples no longer fails when the configuration file has an empty `rules:` line: the editor writes `rules: []` before it adds a rule.
- The document selector of the Warnings and Fix list panes now works when Revit gives no application: it keeps the **All** entry until the application is available.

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

