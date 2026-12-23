---
tags:
  - documentation
  - revit
lang: en
---

> [[Documentation|Documentation index]] · Language: **English** · [[Экспериментальные возможности|Русский]]

# Experimental features

Experimental features are new features of Revit Linter that are still in development. They are separate from [[Diagnostic list pane|preview checks]]: an experimental feature is a whole new feature, while a preview check is one check.

## Turn the mode on

1. On the **Diagnostics** ribbon tab, click [[Settings]].
2. Select **Experimental features**.

Other settings in the window, including the **Reports** section, are described on the [[Settings]] page.

## Batch check of families

With the mode on, the tool bar of every pane with results shows a second run button with a checklist, next to **Run diagnostics**.

1. Click the button. The batch-check window opens with **Add files** and **Add folder**; no file dialog opens by itself.
2. Press **Add folder** to add the families of a folder, and **Add files** to add files. **Include subfolders** makes a folder bring the families of its subfolders too. The window shows the family files the sources produced.
3. Press **Check**. Revit opens each family in memory, checks it and closes it without saving, so the files on disk stay as they are.
4. When the batch ends, the save dialog offers one report with the findings of every file. The formats are the same as in the [[Warnings pane|Warnings]]: HTML, CSV, JSON and YAML.

A file that is already open in Revit is skipped, because checking it would touch the family you are editing. A file whose name matches another open Revit document is skipped too, because Revit cannot open two documents with the same name at once; close that document to check the file. A file that is not a family document is skipped before it opens. A file that cannot be read becomes a row in the report instead of stopping the batch. When two selected files share a name, the list adds the folder and the report adds the full path.

Press **Cancel** to stop the batch after the current file, or close the window; the report covers the files that finished.

Revit warnings that the opened files raise are suppressed, so no warning dialog stops the batch. A file that raises a Revit error is rolled back and reported as failed instead of blocking the run.

When preview checks are enabled, as described in [[Diagnostic list pane|Diagnostic list]], the batch asks you to continue before it starts.

## Diagnostic triggers

With the mode on, the app reads the optional `triggers.config.yaml` in the configuration folder. A trigger starts the selected checks on a local schedule or after a document event and writes a report to the configured destinations without changing the panes. [[Diagnostic triggers]] describes every field, the confirmation prompt and the snooze behavior.

## Related

- [[Ribbon buttons]]
- [[Diagnostic list pane|Diagnostic list]]
- [[Diagnostic triggers]]

[[User interface|← User interface]]

[[Documentation|← Documentation index]]
