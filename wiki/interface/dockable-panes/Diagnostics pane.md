---
lang: en
---

> Language: **English** · [[Панель диагностики|Русский]]

Panel with the list of all available diagnostics.

---
Actions:
- View the code and description of a diagnostic
- Enable/disable a diagnostic (diagnostics)
- Change the severity level of a diagnostic (diagnostics)
- Open the YAML rule configuration of a row with the document button of that row; the button opens a menu with **Open**, **Open with…** (the Windows application chooser), **Open in Notepad** and **Show in File Explorer**. The same menu returns a built-in check to its default values (**Reset to defaults**) or deletes an example or your own rule (**Delete diagnostic**); deleting asks for confirmation. The change is saved to `diagnostics.config.yaml` when you toggle a diagnostic or change its severity
- Open the documentation of a row with the question-mark button of that row
- Open the configuration folder with the folder button at the right edge of the tool bar
- Open the pane settings with the gear button at the right edge of the tool bar; **Preview checks** shows the built-in checks that are still in preview
- Run a [[Experimental features|batch check of family files]] with the checklist button next to **Run diagnostics**; the button appears only while the experimental features are on
- Reset the built-in checks to their defaults with the settings-reset button of the tool bar, after confirmation: they get the default severity and visibility. User diagnostics are not affected
- A diagnostic with `isHidden: true` is not shown in the list, does not run and does not appear in reports; remove the field or use reset to show it again
- A built-in check added after your last start appears off and marked with a star after its code, and an alert above the table offers to enable the new checks; **Enable** turns them on, **Decide later** hides the offer until the next start, and the close button leaves them off. The first start of the product enables the checks it ships with
---
Features:
- Search, sort, and filter the diagnostics list; the **Filters** button chooses which rows the table shows
- The table controls, including the search switches, columns and the saved view, are shared with the other panes; see [[Dockable panes#Shared table controls]]. The practical tour resets the view for its own session without replacing the saved one
- The **Last run** column shows how long each diagnostic took during the last full run of the active document, for example `24 ms` or `1.4 s`, so a slow check is easy to spot. A dash means the diagnostic has not run in this document during this session; a disabled or ignored diagnostic keeps the value of its last run. The **Run diagnostics** button fills the column, while the automatic recheck after a model change does not, because it visits only the changed elements
- Find diagnostics by tag: the **Tags** column shows the tags of each diagnostic, and clicking a tag puts `#tag` in the search box. Without `#`, the search looks only at the code and the description. See [[Diagnostic tags]] for the matching rules and the full tag list
- Copy text
- Batch enable/disable diagnostics: check or uncheck all or only the visible rows, and invert the selection

Hover over a toolbar or row button to see what it does; the question-mark button of the tool bar opens this page. While the tooltip is shown, press **F1** to open this page in the default browser.

## Preview checks

Some built-in checks are still in preview. The gear button at the right edge of the tool bar opens the pane settings, where **Preview checks** shows them. While the mode is off, preview checks are hidden and do not run.

When an update adds preview checks and the mode is off, an alert above the table offers **Enable**, **Don't enable** and **Decide later**. **Enable** turns the mode on and leaves the new checks off, marked with a flask after the code; **Don't enable** keeps the mode off and stops the offer; **Decide later** or the close button hides the alert until the next start. When the mode is already on, new preview checks run and the pane only warns that they are on. When you run diagnostics with the preview mode on, a dialog asks you to save or synchronize the model first; **Don't show again** in that dialog suppresses it permanently.

Preview checks carry the flask icon and the `Preview` tag, so `#Preview` finds them. A check that is both new and preview carries the star and the flask.

When a preview check becomes a regular check, it keeps its state. If it is off, the pane offers to enable it like a new check; a check that is on stays on.

The pane shows one alert at a time and counts the ones waiting behind it; handling the first one brings the next.
