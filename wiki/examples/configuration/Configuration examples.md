---
aliases:
  - configuration examples
lang: en
---

> [[Documentation|Documentation index]] · Language: **English** · [[Примеры конфигурации|Русский]]

The example configurations are installed by the [[Getting started button|welcome window]], or you can copy them by hand.

| File | Contents |
| --- | --- |
| `diagnostics.config.yaml` | The example rules: six element checks, six collision rules and three project-parameter rules. The first element check, `CSTM001`, fills an empty Comments parameter. |
| `practical-tour.config.yaml` | The managed rule for the practical tour. It is installed when the tour starts. |

The formulas reference parameters by `BuiltInParameter` name, so the rules work in any Revit language.

## Checks from the ADSK templates

The welcome window also offers check blocks generated from the ADSK project templates. A block contains a project-parameter rule for its discipline and fill checks for the Text and MultilineText parameters bound to element categories. Install only the blocks of your disciplines: a model created from another discipline template does not have those parameters, and the rule would report them as missing. The welcome window picks the block variant that matches your Revit version.

A fill check reports any empty parameter, including one that a company standard leaves optional on purpose: for example `ADSK_Примечание` or the rows of the sheet stamp (`ADSK_Штамп*`) are often empty by design. Such a check keeps reporting until the value is filled, so deactivate or remove it from the installed `examples\diagnostics.config.yaml` when your company standard does not require the value.

## File structure

Every rule declares its module through `type`:

```yaml
version: 2
rules:
  - type: custom
    code: "CSTM001"
    ...
  - type: collision
    code: "CLSN101"
    ...
  - type: parameter
    code: "PRMTR101"
    ...
```

`custom` and `collision` rules are element checks; `parameter` rules are document checks. A `builtIn` entry overrides the activity, severity or visibility of a check that ships with the app and contains only `code`, `isActive`, `severity` and `isHidden`.

## Discipline blocks

In the example, every discipline is enclosed in a pair of comment lines:

```yaml
# >>> section: mep — MEP systems
- type: "collision"
  code: "CLSN101"
  ...
# <<< section: mep
```

The welcome window keeps only the blocks of the selected disciplines (`mep`, `architecture`, `structure`). When copying by hand, delete the blocks you do not need or leave them all.

## What to keep in mind

- Collisions are searched inside one document by default. The example rules do not enable `includeLinks`, so linked models do not take part; set `includeLinks: true` on a rule to compare with them, and linked hits stay text-only in the report. The MEP rule sets `ignoreConnectedElements: true`, because a fitting, accessory or equipment item touches its connected curve by design. A rule selects elements by category and class, so it cannot tell a structural wall from an architectural one. Run a block in the model of its discipline, or narrow it with `takeDocument`.
- `groupBy` is a constant in the examples, so every selected element is compared with every other one. Replace it with a formula to compare elements only inside a group.
- The project parameter rules use names and GUIDs from the ADSK shared parameter file. The binding type, categories and group are an example of a company standard; adjust them to your template.
- The example's project parameter rules use the `group` format of Revit 2024 and newer. For Revit 2021–2023 replace it with a `BuiltInParameterGroup` name such as `PG_DATA`; a rule whose `group` does not fit the running Revit version is skipped when the file is loaded. The welcome window converts the group automatically. See [[Project parameter checks]].
- The example rules carry a `tags` list. Tags are free text: they let you find a rule on the panes and appear in exported reports. Every rule starts with its discipline tag, spelled in the language of the file: `Shared`/`Общие`, `Systems`/`Системы`, `Architecture`/`Архитектура` and `Structure`/`Конструкции`. Adjust them to your own conventions; a rule without `tags` has none. The example rules declare `Project`, because their `takeDocument` restricts them to project documents.

## Working configuration

Revit Linter reads the working `diagnostics.config.yaml` in the [[Configuration file locations|configuration folder]] for the current Revit version. For example, Revit 2025 uses:

`C:\Users\{UserName}\Documents\Revit Linter\2025\`

The easiest way to open this folder is the [[Configuration folder button|configuration folder button]] on the Diagnostic list pane. To use the example by hand, copy it to that folder as `diagnostics.config.yaml`.

`examples\diagnostics.config.yaml` is read too, after the user file. A file must declare `version: 2`.

[[Documentation|← Documentation index]]
