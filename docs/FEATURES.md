# Product scope

The concise contract for the product's current scope. Detailed user instructions live in the bilingual [Wiki](../wiki/Home.md); implementation constraints live in [Architecture decisions](architecture.md).

## Included

- Run built-in and YAML-configured diagnostics against Revit projects and families.
- Check a saved family against its type catalog: report 6 or more types beyond the default type, with or without a catalog, and cite the Autodesk advice to use a catalog for such families, warn when the family keeps types that the catalog does not list, report a family that stores its own types inside the family and in a catalog at the same time, and report a type parameter that the catalog does not list.
- Fix a family catalog finding in one action: create the catalog and remove the types from the family, add the missing types and remove them, move the catalog types into the family and delete the catalog, move the family types into the catalog and remove them, or add the missing parameters. Every fix that writes or deletes the catalog file asks for confirmation first. The catalog and the values follow the Autodesk type catalog format, and the family change is undone with the transaction while the catalog file is not.
- Present findings by severity, diagnostic code, target type and tags, with typed element links and localized messages; type `#` before a tag name to search by tags, and clicking a tag does the same.
- Apply configured fixes through Revit-safe transactions and report their results: a fix pipeline can delete its elements or write a parameter value computed by the formula language.
- Ignore a finding for its element or for the whole document, review and remove entries in the built-in **Ignore list** pane, and keep the list inside the model.
- Choose which data columns each of the four tables shows from a tool bar button, with the choice remembered per user across Revit versions; the search text, the search switches, the filter choice and the sort order of each table are remembered the same way, and a column keeps the width the user dragged it to; the row action buttons always stay visible, at least one data column stays visible, the current sort survives hiding its column, and a guided step shows a hidden column only for the duration of that step. The diagnostics table shows the duration of each check's last full run in the active document, so a slow check is easy to spot.
- Highlight diagnostic targets through reversible, composable visualization pipelines; a built-in finding whose target is a view, a sheet included, opens that view instead of the shared 3D visualization view.
- Colour the findings of the active document in the 3D visualization view as a heat map: the hue shows the most severe check of each element and the brightness the number of distinct failed checks of that severity; the view uses fine detail and a shaded display, the rest of the model is 99% transparent with its lines fading into the background, and levels, scope boxes, grids and untargeted linked models are hidden, so the findings stand out.
- Export the displayed findings as a self-contained HTML report or as CSV, JSON and YAML data, including each finding's tags.
- Configure every rule in one `diagnostics.config.yaml` per Revit version: `type` selects the module, `builtIn` entries override the activity, severity and visibility of product checks, and `isHidden` removes a diagnostic from the interface, execution and reports.
- Keep an existing user's behavior stable across updates: a built-in check added after the user's last start stays off, is marked as new in the Diagnostics pane and is offered once through an inline alert with Enable and Decide later buttons; the first start of the product keeps the shipped checks enabled, Decide later hides the offer until the next start, and declining the offer leaves the new checks off. Inline alerts are shared by the panes and come in Info, Success, Warning and Error tones.
- Mark a built-in check as preview with the collector's `CreatePreview` helper: it sets the `IsPreview` flag and derives the `Preview` tag for display and search. While the preview mode is off, preview checks are hidden and do not run; the gear popup of the Diagnostics pane switches the mode. An update that adds preview checks offers to enable the mode with Enable, Don't enable and Decide later, leaves the new checks off and marks them with a preview icon; with the mode on, the new checks run and the pane only warns. A run started with the preview mode on first shows a dialog that asks to save or synchronize the model, with a permanent Don't show again choice. A preview check that becomes regular while it is off is offered like a new check, and a check that is on stays on.
- Introduce the add-in on first start with a welcome wizard that opens on a contents page naming every step with a one-line description, and that can install one example configuration by discipline, together with optional project-parameter checks and per-parameter element fill checks generated from the ADSK Revit 2021 project templates; the wizard offers them on every supported Revit version and installs the parameter group spelling of the running version (Revit 2021-2027).
- Offer an optional observational practical tour in a dockable pane along the real workflow (model, diagnostics, findings, show, fix or ignore, export report, then export it again in another format); the tour never runs diagnostics, modifies the model, or applies fixes by itself.
- Back the tour with a managed TOUR001 training check that is visible only while a tour session is active: from the selection step on the diagnostics pane shows that check alone, pausing hides it, returns the user's own checks with their states untouched and clears the training findings, and starting a tour restores the pane search, filters and sort order. Progress and opt-out are stored separately for each Revit version; a resumed tour continues at its run checkpoint so it always explains fresh findings.
- Show the tour pane only while a tour session is active; after opt-out, completion or refusal it stays hidden.
- Offer disposable copies of the official Autodesk samples of the running Revit version as tour starting points, with a ribbon fallback when automatic opening fails.
- Check for new stable releases through the standalone updater at sign-in or on demand, announce them with a Windows notification offering a verified download of the release MSI, and at every Revit start show a three-button prompt with **Close**, **Skip this update** and **Update**; **Skip this update** also suppresses the Windows notification for that version until a newer stable release exists.
- Provide English and Russian UI resources, theme-aware WPF presentation and structured diagnostic logs.
- Package the supported Revit 2021–2027 variants and the shared updater as one per-user MSI release.

## Compatibility contract

- Serialized diagnostic codes, configuration keys and message placeholders are user-facing contracts.
- Diagnostic configuration uses one `diagnostics.config.yaml` per Revit version with a `type` discriminator; at startup the legacy split files of every Revit version are moved into a `legacy` folder and never read again, one warning per product version links to the migration guide, there is no persistent banner or per-version notice, and nothing is deleted.
- The managed practical-tour file is refreshed automatically when it is not in the current format, and installing examples backs up an existing, different `examples\diagnostics.config.yaml` to `.bak-<timestamp>` before replacing it; an identical file is left untouched.
- The in-document ignore list is persisted user data with its own schema version; a list written by a newer product version is read as empty instead of being reinterpreted.
- Revit-version-specific API differences stay behind compatibility boundaries.
- Headless logic must remain usable without a running Revit process; operations on live Revit objects use the dedicated Revit test infrastructure.

## Outside the current scope

- Running hosted Revit integration tests in GitHub Actions.
- Merging localization satellite assemblies into the main add-in assembly.
- Treating the sandbox and benchmarks as part of the production add-in or its release payload.

When product behavior changes, update this summary and the affected Wiki pages in the same change.
