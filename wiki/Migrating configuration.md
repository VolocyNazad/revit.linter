---
lang: en
---

> [[Documentation|Documentation index]] · Language: **English** · [[Миграция конфигурации|Русский]]

# Migrating configuration

> **Historical documentation.** Product support for moving the old files and showing the migration warning was removed in `4.0.0`. This page remains for users who skip several versions and need the manual conversion steps.

Older versions of Revit Linter read three separate files: `config.yaml`, `collision.config.yaml` and `parameter-element.config.yaml`. Configuration format 2 reads one `diagnostics.config.yaml` for each Revit version. **The app does not read the old files.**

On the first start after the update, the app moves the old files of every Revit version folder into a `legacy` subfolder. When it finds old files, it shows one warning that opens this page. The old files stay on disk.

## Where the old files are now

The app scans every version folder under `Documents\Revit Linter\<year>\` and keeps the subfolder layout:

| Old location | New location |
| --- | --- |
| `<year>\config.yaml` | `<year>\legacy\config.yaml` |
| `<year>\collision.config.yaml` | `<year>\legacy\collision.config.yaml` |
| `<year>\parameter-element.config.yaml` | `<year>\legacy\parameter-element.config.yaml` |
| `<year>\examples\` copies | `<year>\legacy\examples\` |

## What to do

Move the rules by hand, in this order. The app moves no rule for you: after the warning, everything is up to you. Before you start, copy the whole configuration folder, for example to `2025-backup`.

1. Open the configuration folder: on the [[Diagnostic list pane|Diagnostic list]], press [[Configuration folder button|Open configuration folder]] on the toolbar at the right edge. Each Revit version has its own folder and its own `diagnostics.config.yaml`.
2. Create or open `diagnostics.config.yaml` in that folder. If the file does not exist, start Revit Linter once: the app creates it with the format header only. You can also create the file by hand.
3. Move the rules into the `rules:` list of `diagnostics.config.yaml` and give every rule the `type` of the file it came from:
   - rules from `config.yaml` get `type: custom`;
   - rules from `collision.config.yaml` get `type: collision`;
   - rules from `parameter-element.config.yaml` get `type: parameter`.

   Keep the other fields of each rule unchanged:

   ```yaml
   version: 2
   rules:
     - type: custom
       code: "CSTM001"
       ...
     - type: collision
       code: "CLSN101"
       ...
   ```

4. Restore the switches:
   - for your own rules, set `isActive` and `severity` on the rule itself;
   - for built-in checks, add entries at the end of the rule list, under `# Built-in overrides`:

   ```yaml
   # Built-in overrides
   - type: builtIn
     code: "SHRD003"
     isActive: false
     severity: "Warning"
   ```
5. Add the findings you want to keep ignoring again, through the lightbulb menu or the [[Ignoring pane|Ignore list]].
6. If you installed the examples, install them again from **Getting started**. The wizard offers the examples step again and writes the new `examples\diagnostics.config.yaml`.
7. Save the file and let Revit Linter reload it. The [[Diagnostic list pane|Diagnostic list]] shows the new list. Check that the expected rules are there and that the notification names any skipped rule. Fix the rule and save the file again.

## One file, one failure domain

All rules now live in one file, so one YAML error or a wrong `version` disables every rule in `diagnostics.config.yaml`. Keep the folder copy from before the steps, so you can restore the last working file quickly.

## Visualization default

A migrated rule without `visualizations` now gets the current default pipeline, **Show and select**. The old format default was **Show**. If you want the old behavior, name the visualization in the rule.

## The practical tour

The app installs the managed `tour\practical-tour.config.yaml` itself. When an old-format copy is stale, the app replaces it at startup, with no action or error dialog for you. You do not migrate this file.

## If something is skipped

The notification starts with the file name and the rule code, for example:

`diagnostics.config.yaml: rule 'CLSN101' was skipped: the andTake field is missing`

Fix the rule and save the file again. The app ignores a file with a `version` other than `2` and reports the whole file. A file that is not valid YAML is read as empty.

[[Documentation|← Documentation index]]
