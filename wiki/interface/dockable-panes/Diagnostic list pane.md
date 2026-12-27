---
lang: en
---

> [[Documentation|Documentation index]] · Language: **English** · [[Панель проверок|Русский]]

Revit shows this pane as **Diagnostic list**.

![The Diagnostic list pane with the check table](assets/diagnostics-pane-en.png)

Panel with the list of all available checks.

---
Actions:
- View the code and description of a check
- Enable/disable a check
- Change the severity level of a check; the same actions are available in the **Check settings** submenu of a finding menu in the [[Warnings pane]]
- Open the YAML rule configuration of a row with the document button of that row; the button opens a menu with **Open**, **Open with…** (the Windows application chooser), **Open in Notepad** and **Show in File Explorer**. The same menu returns a built-in check to its default values (**Reset to defaults**) or deletes an example or your own rule (**Delete diagnostic**); deleting asks for confirmation. A row also shows a direct action button: a reset button for a built-in check and a delete button for an example or your own rule. The change is saved to `diagnostics.config.yaml` when you toggle a check or change its severity
- Open the documentation of a row with the question-mark button of that row
- Open the configuration folder with the folder button at the right edge of the tool bar
- Open the pane settings with the gear button at the right edge of the tool bar; **Preview checks** shows the built-in checks that are still in preview
- Run a [[Experimental features|batch check of family files]] with the checklist button next to **Run diagnostics**; the button appears only while the experimental features are on
- Reset the built-in checks to their defaults with the settings-reset button of the tool bar, after confirmation: they get the default severity and visibility. User checks are not affected
- A check with `isHidden: true` is not shown in the list, does not run and does not appear in reports; remove the field or use reset to show it again
- A built-in check added after your last start appears off and marked with a star after its code, and an alert above the table offers to enable the new checks; the alert names the check, and when several checks are offered it lists them, showing the first three and folding the rest behind the expander. **Enable** turns them on, **Decide later** hides the offer until the next start, and the close button leaves them off. The first start of the app enables the checks it ships with
---
Features:
- Search, sort, and filter the check list; the **Filters** button keeps only the checks of the selected object type: element or document
- The table controls, including the search switches, columns and the saved view, are shared with the other panes; see [[Dockable panes]]. The practical tour resets the view for its own session without replacing the saved one
- The **Last run** column shows how long each check took during the last full run of the active document, for example `24 ms` or `1.4 s`, so a slow check is easy to spot. A dash means the check has not run in this document during this session; a disabled or ignored check keeps the value of its last run. The **Run diagnostics** button fills the column, while the automatic recheck after a model change does not, because it visits only the changed elements
- Find checks by tag: the **Tags** column shows the tags of each check, and clicking a tag puts `#tag` in the search box. Without `#`, the search looks only at the code and the description. See [[Check tags]] for the matching rules and the full tag list
- Configuration problems of the diagnostic rules are shown by an inline notification in the pane and disappear after the file is fixed
- Copy text
- Batch enable/disable checks: check or uncheck all or only the visible rows, and invert the selection
- The pane also has the shared check controls: run, pause and **On active view**.

## Preview checks

Some built-in checks are still in preview. The gear button at the right edge of the tool bar opens the pane settings, where **Preview checks** shows them. While the mode is off, preview checks are hidden and do not run.

When an update adds preview checks and the mode is off, an alert above the table names them the same way and offers **Enable**, **Don't enable** and **Decide later**. **Enable** turns the mode on and leaves the new checks off, marked with a flask after the code; **Don't enable** keeps the mode off and stops the offer; **Decide later** or the close button hides the alert until the next start. When the mode is already on, new preview checks run and the pane only warns that they are on, naming the new checks the same way. When you run the checks with the preview mode on, a dialog asks you to save or synchronize the model first; **Don't show again** in that dialog suppresses it permanently.

Preview checks carry the flask icon and the `Preview` tag, so `#Preview` finds them. A check that is both new and preview carries the star and the flask.

When a preview check becomes a regular check, it keeps its state. If it is off, the pane offers to enable it like a new check; a check that is on stays on.

The pane shows one alert at a time and counts the ones waiting behind it; handling the first one brings the next.

[[Documentation|← Documentation index]]
