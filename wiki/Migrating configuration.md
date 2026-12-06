---
lang: en
---

> [[Documentation|Documentation index]] · Language: **English** · [[Миграция конфигурации|Русский]]

# Migrating configuration

Revit Linter used to read three separate files: `config.yaml`, `collision.config.yaml` and `parameter-element.config.yaml`. Configuration format 2 reads one `diagnostics.config.yaml` per Revit version. **The old files are not read at all.**

On the first start after the update, the app moves the old files of every Revit version folder into a `legacy` subfolder and shows one warning when it found old files. The warning opens this page. The old files stay on disk.

## Where the old files are now

The app scans every version folder under `Documents\Revit Linter\<year>\` and preserves the subfolder layout:

| Old location | New location |
| --- | --- |
| `<year>\config.yaml` | `<year>\legacy\config.yaml` |
| `<year>\collision.config.yaml` | `<year>\legacy\collision.config.yaml` |
| `<year>\parameter-element.config.yaml` | `<year>\legacy\parameter-element.config.yaml` |
| `<year>\examples\` copies | `<year>\legacy\examples\` |

## What to do

Migrate by hand, in this order. The app moves no rule for you: everything after the warning is your responsibility. Before you start, copy the whole configuration folder, for example to `2025-backup`.

1. Open the configuration folder: in the [[Diagnostic list pane|Diagnostic list]], press [[Configuration folder button|Open configuration folder]] on the toolbar at the right edge. Every Revit version has its own folder and its own `diagnostics.config.yaml`.
2. Create or open `diagnostics.config.yaml` in that folder. If the file does not exist yet, start Revit Linter once: the app creates it with the normal format header only. You can also create the file by hand.
3. Move the rules into the `rules:` list of `diagnostics.config.yaml` and give every rule the `type` of the file it came from:
   - rules from `config.yaml` get `type: custom`;
   - rules from `collision.config.yaml` get `type: collision`;
   - rules from `parameter-element.config.yaml` get `type: parameter`.

   Keep the rest of each rule unchanged:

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

4. Reproduce the switches:
   - for your own rules, set `isActive` and `severity` on the rule itself;
   - for built-in checks, add entries at the end of the rule list, under `# Built-in overrides`:

   ```yaml
   # Built-in overrides
   - type: builtIn
     code: "SHRD003"
     isActive: false
     severity: "Warning"
   ```
5. Re-ignore the findings you want to keep ignoring. Use the lightbulb menu or the [[Ignoring pane|Ignore list]] to add them again.
6. If you installed the examples, reinstall them from **Getting started**. The wizard offers the examples step again and writes the new `examples\diagnostics.config.yaml`.
7. Save the file and let Revit Linter reload it. The [[Diagnostic list pane|Diagnostic list]] shows the new list. Verify that the expected rules are there and that any skipped rule is reported, then fix the rule and save the file again.

## One file, one failure domain

All rules now live in one file, so a single YAML error or a wrong `version` disables every rule in `diagnostics.config.yaml` at once. Keep the folder copy from before the steps so you can restore the last working file quickly.

## Visualization default

A migrated rule that omits `visualizations` now gets the current default pipeline, **Show and select**. The earlier format default was **Show**. If you want the old behavior, state the visualization explicitly in the rule.

## The practical tour

The managed `tour\practical-tour.config.yaml` is installed by the app. A stale copy in an old format is refreshed automatically at startup: there is no user action and no error dialog. You do not migrate this file.

## If something is skipped

The notification starts with the file name and the rule code, for example:

`diagnostics.config.yaml: rule 'CLSN101' was skipped: the andTake field is missing`

Fix the rule and save the file again. A file with `version` other than `2` is reported as a whole and ignored. A file that is not valid YAML is treated as empty.

[[Documentation|← Documentation index]]
