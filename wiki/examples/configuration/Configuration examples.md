---
aliases:
  - configuration examples
lang: en
---

> [[Documentation|Documentation index]] · Language: **English** · [[Примеры конфигурации|Русский]]

The [[Getting started button|welcome window]] installs the example configurations. You can also copy them by hand.

| File | Contents |
| --- | --- |
| `diagnostics.config.yaml` | Example rules: six element checks, seven collision rules and three project parameter rules. The first element check, `CSTM001`, fills an empty Comments parameter. |
| `practical-tour.config.yaml` | The managed rule of the practical tour. The app installs it when the tour starts. |
| `triggers.config.yaml` | A commented example of the optional diagnostic triggers file. The welcome window can install it into the `examples` folder, where the app reads it after the user file; copy it next to `diagnostics.config.yaml` to use it as the working file; see [[Diagnostic triggers]]. |

The formulas name parameters by `BuiltInParameter`, so the rules work in any Revit language.

## Checks from the ADSK templates

The welcome window also offers check blocks built from the ADSK project templates. A block holds a project parameter rule for its discipline and fill checks for the Text and MultilineText parameters bound to element categories. Install only the blocks of your disciplines: a model created from another discipline template lacks those parameters, and the rule reports them as missing. The welcome window picks the block version that matches your Revit version.

A fill check reports an empty parameter even when the company standard leaves it optional on purpose. For example, `ADSK_Примечание` and the rows of the sheet stamp (`ADSK_Штамп*`) are often empty by design. Such a check keeps reporting until someone fills the value. If your company standard does not require the value, deactivate or remove the check from the installed `examples\diagnostics.config.yaml`.

## File structure

Every rule declares its kind in `type`:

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

`custom` and `collision` rules check elements, and `parameter` rules check the document. A `builtIn` entry overrides the activity, severity or visibility of a built-in check; it holds only `code`, `isActive`, `severity` and `isHidden`.

## Discipline blocks

In the example, each discipline sits between a pair of comment lines:

```yaml
# >>> section: mep — MEP systems
- type: "collision"
  code: "CLSN101"
  ...
# <<< section: mep
```

The welcome window keeps only the blocks of the disciplines you select (`mep`, `architecture`, `structure`). If you copy the file by hand, delete the blocks you do not need or keep them all.

## What to keep in mind

- By default the app searches for collisions inside one document. The examples do not enable `includeLinks`, so linked models do not take part. Set `includeLinks: true` on a rule to compare with them; hits in linked models stay text-only in the report.
- The MEP rule sets `ignoreConnectedElements: true`, because a fitting, accessory or equipment item touches its connected curve by design.
- A rule selects elements by category and class, so it cannot tell a structural wall from an architectural one. Run a block in the model of its discipline, or narrow it with `takeDocument`.
- `groupBy` is a constant in the examples, so every selected element is compared with every other one. Replace it with a formula to compare elements only inside a group.
- The project parameter rules use names and GUIDs from the ADSK shared parameter file. The binding type, categories and group are an example of a company standard; adjust them to your template.
- The project parameter rules in the example use the `group` format of Revit 2024 and newer. For Revit 2021–2023, replace it with a `BuiltInParameterGroup` name such as `PG_DATA`. The app skips a rule whose `group` does not fit your Revit version. The welcome window converts the group automatically. See [[Project parameter checks]].
- The example rules carry a `tags` list. Tags are free text: they let you find a rule on the panes and they appear in exported reports. Every rule starts with its discipline tag, spelled in the language of the file: `Shared`/`Общие`, `Systems`/`Системы`, `Architecture`/`Архитектура` and `Structure`/`Конструкции`. Adjust them to your conventions; a rule without `tags` has none. The example rules declare `Project`, because their `takeDocument` limits them to project documents.

## Working configuration

Revit Linter reads the working `diagnostics.config.yaml` from the [[Configuration file locations|configuration folder]] of the current Revit version. For example, Revit 2025 uses:

`C:\Users\{UserName}\Documents\Revit Linter\2025\`

The easiest way to open this folder is the [[Configuration folder button|configuration folder button]] on the Diagnostic list. To use the example by hand, copy it to that folder as `diagnostics.config.yaml`.

The app also reads `examples\diagnostics.config.yaml`, after your file. Every file must declare `version: 2`.

[[Documentation|← Documentation index]]
