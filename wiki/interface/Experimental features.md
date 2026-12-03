---
tags:
  - documentation
  - revit
lang: en
---

> Language: **English** · [[Экспериментальные возможности|Русский]]

# Experimental features

Experimental features are new parts of Revit Linter that are still in development. They are separate from preview checks: an experimental feature is whole new functionality, while a preview check is one diagnostic.

## Turn the mode on

1. On the **Diagnostics** ribbon tab, click **Settings**.
2. Select **Experimental features**.

The same window has a **Reports** section. **Open the report after export** is on by default and opens the saved report in the application associated with its type, both from the report pane and from the batch check. **Reset to defaults** restores every setting on the page: the experimental features go off and the report opens after export again.

The choice is remembered for the current user. While the mode is off, the controls of the experimental features stay hidden.

## Batch check of families

With the mode on, the tool bar of every results pane shows a second run button with a checklist, next to **Run diagnostics**.

1. Click the button.
2. Select the family files (`.rfa`) in the file dialog.
3. Watch the progress. Revit opens each family in memory, checks it and closes it without saving, so the files on disk stay as they are.
4. When the batch ends, the save dialog offers one report with the findings of every file. The formats are the same as in the [[Diagnostic reports pane|diagnostic results]]: HTML, CSV, JSON and YAML.

A file that is already open in Revit is skipped, because checking it would touch the family you are editing. A file that is not a family document is skipped before it opens. A file that cannot be read becomes a row in the report instead of stopping the batch.

Press **Cancel** to stop the batch after the current file, or close the window; the report covers the files that finished.

When preview checks are enabled, as described in [[Diagnostics pane|Diagnostics]], the batch asks you to continue before it starts.

## Related

- [[Ribbon buttons|Ribbon buttons]]
- [[Diagnostics pane|Diagnostics pane]]

[[User interface|← User interface]]
