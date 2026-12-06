---
lang: en
---

> [[Documentation|Documentation index]] · Language: **English** · [[Параметры проверок|Русский]]

This page lists the fields that every rule in `diagnostics.config.yaml` shares. The fields of one module are on its own page: [[User checks]], [[Collision checks]] and [[Project parameter checks]].

| Field | Type | Applies to | Purpose |
| :--- | :--- | :--- | :--- |
| `type` | string | every rule | The module of the rule: `custom`, `collision`, `parameter` or `builtIn`. |
| `code` | string | every rule | Unique identifier of the check, written as `[Prefix][Number]`. |
| `description` | string | `custom`, `collision`, `parameter` | Short description shown in the Diagnostic list pane. |
| `message` | string | `custom`, `collision`, `parameter` | Message template of a finding. The placeholders are listed in [[Message placeholders]]; the default is the localized generic template. |
| `severity` | enum | every rule | [[Severity levels\|Severity level]]: `Message`, `Warning` or `Error`. Defaults to `Message`. |
| `isActive` | boolean | every rule | Whether the rule runs. Defaults to `true`. |
| `isHidden` | boolean | every rule | Hides the rule from the panes, the run list and the reports, and stops it from running. Stronger than `isActive`. Defaults to `false`. |
| `isObsolete` | boolean | `custom`, `collision`, `parameter` | [[Obsolete checks\|Marks the rule as obsolete]]. Defaults to `false`. |
| `obsoleteDescription` | string | `custom`, `collision`, `parameter` | Why the rule is obsolete and, when one exists, the code of the replacement. Shown when `isObsolete: true`. |
| `tags` | sequence of strings | `custom`, `collision`, `parameter` | Free-text tags used to find the rule in the panes; they appear in reports. See [[Check tags]]. Defaults to none. |

[[Documentation|← Documentation index]]
