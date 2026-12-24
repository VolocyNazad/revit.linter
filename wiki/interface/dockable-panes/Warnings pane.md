---
lang: en
---

> [[Documentation|Documentation index]] · Language: **English** · [[Панель предупреждений|Русский]]

The panel shows check findings for the selected document.

![The Warnings pane with findings](assets/warnings-pane-en.png)

You can work with the findings:

- choose the open document in the **Document** list;
- search by code, message and tag;
- filter by severity and state: actual or obsolete;
- sort by any column;
- navigate to problem elements;
- run available fixes;
- export the displayed results to CSV, JSON, YAML, or an HTML report.

After **Save As**, the list shows the new document name, and the findings of that document stay in the table.

The HTML report contains:

- a severity summary;
- counts by check code;
- the detailed findings table.

The report table has a search box, filters by severity, code, document and tag, sortable columns, grouping by severity, code or document, a **Clear filters** button and a count of the displayed findings.

You can change a column width by dragging the border between two headers. **Reset widths** brings the default widths back, and the widths last while the report is open. Styles and script sit inside the file, so it also works without an internet connection.

Revit shows this pane as **Warnings** in English and **Предупреждения** in Russian.

Type in the search box to show only the findings whose code or message holds the text. The list is updated when you leave the field. The search switches follow the shared table controls in [[Dockable panes]].

## Running the checks

The play button of the tool bar runs every enabled check against the active document. The **On active view** option limits the run to the elements of the active view. A run that takes a noticeable time shows a progress window with the number of finished checks, the check that runs now and how many elements that check has visited. **Stop** lets the check that is running finish and leaves out the rest: the findings of that check and of the earlier ones stay in the list. The pause button does not stop a run; it stops the automatic updates. Editing the model during a run stops it in the same way after the check that is running, because the remaining checks would read a different model. The progress window has its own thread, so **Stop** stays clickable even while a slow check runs.

## Automatic updates

While you edit the document, the list keeps itself current. A changed element is checked again and its rows are replaced, a new element is checked as soon as it appears, and undo and redo count as changes, so a finding comes back when its change is undone. Undo and redo also cover an ignore: for a check that updates automatically, undoing the ignore brings its findings back, and redoing it hides them again. Removing an entry in the Ignore list pane brings its findings back for such a check too. The type catalog file of an open saved family is watched as well: editing, creating or deleting the `.txt` file next to the family checks the family's catalog findings again, so they appear or disappear without a full run. A check that runs only on demand — fragile family parameters and collision rules — is never repeated this way: it waits for an explicit run, because one run takes minutes and changes the document while it works. Updates wait for a short pause in editing, so a run of changes is checked once; findings of document checks refresh a little later than element findings. The pause button at the left of the tool bar stops all of it and stays pressed while the pause is on. The rows stay as they are, so you can work through the list while the model changes under it. Press the button again to resume updates from that moment: changes made during the pause are not applied when it ends.

The button belongs to the shared check controls, so every pane shows it, but it controls only the list of findings. Running the checks again replaces the list as usual. The paused state is kept with the other run options and restored when Revit starts again.

## Row actions

- Click the light-bulb button to open the menu of the finding: its fixes, ignore actions and check settings.
- The **Previous finding** and **Next finding** arrows on the tool bar step through the rows. In the table, click a row to select it, hold Ctrl or Shift to select several rows, and use the Up and Down keys to step or Enter to show the current row.
- In that menu, **Ignore** hides the finding only for its element. For a finding of a document check, **Ignore** hides that check in the whole document.
- Each fix has an **in scope** submenu that applies it to findings of the same check in the document of the selected finding:
  - **Visible rows** — findings that pass the current search, filters and document selection;
  - **Selected rows** — findings whose rows are selected in the table;
  - **Selected elements in model** — findings whose target element is selected in the active document;
  - **In active view** — findings whose target element belongs to the active view of the active document;
  - **All elements** — every finding of the check in that document.
- **Ignore** offers two submenus that apply to findings of the same check in the document of the selected finding:
  - **Ignore only**:
    - **Visible rows** — findings that pass the current search, filters and document selection;
    - **Selected rows** — findings whose rows are selected in the table.
  - **Ignore for**:
    - **Selected elements** — findings whose target element is selected in the active document;
    - **Elements in active view** — findings whose target element belongs to the active view of the active document;
    - **All elements** — every finding of the check in that document.
  The selected-elements and active-view scopes read the selection and active view of the active document, so they find nothing while another document is active. A scope with no findings shows a message and changes nothing. A fix that requires confirmation asks once for the whole run.
- **Check settings** opens a submenu that changes the check that produced the finding. It can enable or disable the check, set its severity with a checkmark on the current level, open the YAML rule configuration and, for a built-in check, reset the check to its defaults. The change is saved in the configuration file for every document. A changed severity updates the findings of that check in the report at once; when the check is disabled, the existing rows stay until the next run.
- Click the eye button to run the only available visualization. If several pipelines are available, the same click opens their menu.
- Click the question-mark button to open the documentation of the finding's check in the default browser: the page of built-in element or document checks, or the page of the module whose configuration file defines the rule.
- Click an element link inside the message to locate that element in the active Revit document.
- A list of element names or identifiers is folded in the message: only its first items are shown, followed by a `+N` counter. Every name in the folded list is quoted, so a name that itself contains a comma stays readable. Click the counter to open the complete list in a popup, which shows one element per line. Only a list value is folded: a long scalar text such as a Revit warning description is never shortened. The search, the sort and the exported report use the complete message.
- Click a tag in the **Tags** column to put `#tag` in the search box and narrow the list to the checks that carry it; see [[Check tags]] for the matching rules. The exported report includes the tags of every finding.
- Select text in the code, message, document, or time columns and copy it normally. The grid is read-only, but text selection and copying remain available.

## Revit context menu

On Revit 2025 and newer, right-click the selected elements in the model to reach the same fixes and ignores without the Warnings pane. The end of the Revit context menu gets the **Diagnostics** submenu, which contains two groups:

- **Fix** lists every unique fix offered by the findings that the Warnings pane currently shows for the selected elements of the active document. A fix is unique by its check code and title, so two checks that offer a fix with the same name keep separate entries.
- **Ignore** lists one entry per check code that has a finding on the selected elements.

Every fix and ignore entry opens the same three scopes:

- **All** — all findings of that check in the active document;
- **In active view** — findings of that check whose target element belongs to the active view;
- **Selected** — findings of that check on the selected elements.

A chosen action goes through the same confirmation, transaction, Fix list row and report update as the finding menu. The menu never runs checks: it adds nothing while the current report has no finding for the selected elements. Revit 2021–2024 have no context menu API for add-ins, so the submenu appears only on Revit 2025–2027.

## Findings heat map

The thermometer button of the tool bar colours the findings of the active document in the persistent **Revit Linter — Visualization** 3D view. The colour of an element follows its most severe check:

- the hue is the severity: red is an error, orange is a warning, and blue-grey is an informational message;
- the brightness grows with the number of distinct checks of that severity that the element fails. Only the most severe checks count, so an element with one error and many warnings uses the error colour with a count of one.

The counts use fixed bands — 1, 2, 3–4, 5–8, 9–16 and 17 or more — so the same number of checks always maps to the same colour. The heat map is built from every finding of the active document in the report; the search and the filters of the table do not change the map. A missing document, a family document, an empty report, findings without 3D geometry, or a heat map failure is reported by an inline notification above the table.

Only elements with model geometry that the visualization view displays are coloured. Findings whose target is not such an element are skipped, including links, system, spatial, analytical and annotation elements. The visualization view uses fine detail and a shaded display, and it is colourless apart from the findings: the surfaces of the other elements become 99% transparent and their lines are drawn in the background colour. The lines of MEP elements take their colour from the system type, so a separate reversible filter fades them, and the centre lines, contours and rise and drop symbols of MEP elements are hidden. The background is reversible category graphic overrides and MEP filters, and the coloured findings are reversible temporary selection filters, so the map needs one call per category, one call for the MEP elements and one per colour group instead of one per element. The map starts the view from the reference state of a finding visualization: no view template, fine detail, shaded display, no section box, no view filters and all categories visible. Removing the map leaves the view in that reference state. While the map is applied, the levels, the scope boxes, the grids, the MEP zones, the subcategories of the MEP categories, the linked models and every analytical and annotation category are hidden in the visualization view, and the piping and duct systems are skipped. Click the button again to remove the colour and return the view to the reference state, including the visibility of those categories. A new check run, switching to another document and closing the document also remove the map; editing the model does not, so the map stays a snapshot until the button is pressed again.

The map and a finding visualization both colour the same 3D view with graphic overrides, so only one of them is shown at a time. Applying the map restores an active visualization, and showing a finding removes the map.

## Columns

The **Columns** button chooses which data columns the table shows: severity, code, tags, message, document and created. See [[Dockable panes]] for the shared rules. The exported report still carries every column.

> **Note:** An ignored finding disappears from the report immediately and is not reported again. Ignored findings are listed in the [[Ignoring pane|Ignore list]], where an entry can be removed to report the finding again; for a check that runs only on demand, the finding comes back after the next run.

> **Note:** A visualization runs only when the report's document is the active Revit document. Clicking the same visualization for the same finding again restores the previous view state instead of applying it twice. Starting another visualization restores the active one first. A visualization that cannot be applied is reported by an inline notification above the table.

> **Note:** Search, document, severity, and status filters affect both the visible rows and exported content. Filtering does not edit report rows or disable text copying.

[[Documentation|← Documentation index]]
