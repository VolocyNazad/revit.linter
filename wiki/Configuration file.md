---
lang: en
---

> [[Documentation|Documentation index]] · Language: **English** · [[Файл конфигурации|Русский]]

# Configuration file

Revit Linter keeps your check rules in one YAML file for each Revit version. On the first start the app creates this file with a header that explains the format:

`Documents\Revit Linter\<year>\diagnostics.config.yaml`

The app reads these files in this order:

| File | Contents |
| --- | --- |
| `diagnostics.config.yaml` | Your rules and settings. |
| `examples\diagnostics.config.yaml` | The example rules from the welcome window. The file exists only when you installed the examples. |
| `tour\practical-tour.config.yaml` | The rule of the practical tour. The app installs and removes this file itself. |

## File structure

```yaml
# File format version for compatibility checks.
version: 2
rules:
  - type: custom
    code: "CSTM001"
    ...
```

`version` must be `2`. If a file declares a newer version than the running app supports, the app ignores the file. If the file has no supported version, the app ignores it and reports the problem. At startup the app moves the old `config.yaml`, `collision.config.yaml` and `parameter-element.config.yaml` files into a `legacy` folder and no longer reads them. How to move your rules is described in [[Migrating configuration]].

## Rule types

| `type` | Target | Purpose |
| --- | --- | --- |
| `custom` | element | Your own element check. |
| `collision` | element | Compares elements with each other. |
| `parameter` | document | Checks project parameters. |
| `builtIn` | element or document | Overrides a built-in check. |

Each type has its own fields; [[User checks]], [[Collision checks]] and [[Project parameter checks]] describe them. A `builtIn` entry holds only `code`, `isActive`, `severity` and `isHidden`; the app rejects any other field.

## Common fields

Every rule except a `builtIn` override shares these base fields: `type`, `code`, `description`, `message`, `severity`, `isActive`, `isHidden`, `isObsolete`, `obsoleteDescription` and `tags`. [[Check parameters]] explains them. A built-in check without an entry uses its defaults.

## Precedence and conflicts

The app reads the files in the order of the table above and the rules inside a file from top to bottom. When two rules with the same code apply to the same target, the first one wins. A rule in your file never replaces a built-in check with the same code and target: the built-in check wins.

The `TOUR` code prefix belongs to the practical-tour file. When another file declares a rule with this prefix, the app skips the rule and reports a configuration error.

## Editing and reloading

The [[Diagnostic list pane|Diagnostic list]] writes changes made with the checkboxes and the severity list back into `diagnostics.config.yaml`. Only the affected fields change, so comments and the order of the rules stay as they were. A new built-in override goes to the end of the rule list, under the `# Built-in overrides` marker.

Revit Linter watches the files and reloads them after you edit one outside the app. The app skips an invalid rule and names it in a notification; the other rules keep working. A file that is not valid YAML is read as empty and reported.

The document button in a check row opens a menu with actions for that check:

- **Open** shows the file that declares the check. For a built-in check this is the top-level `diagnostics.config.yaml`.
- **Reset diagnostic to defaults** returns a built-in check to its default values.
- **Delete diagnostic** removes an example rule or a rule of your own from its file and asks for confirmation. If it was the last rule, the rule list stays empty.

**Reset diagnostics to defaults** on the Diagnostic list returns every built-in check to its default values. Your own checks do not change.

When a new version adds a built-in check, the app writes an `isActive: false` entry for it on the first start, so an update does not change your set of checks. Turn the check on from the alert above the check table or from its row. On the very first start the app records the checks of that start and turns nothing off.

## Triggers

Diagnostic triggers are configured in a separate optional `triggers.config.yaml` next to this file. The [[Diagnostic triggers]] page describes every field, the sources, confirmation and report destinations.

## Related pages

- [[Diagnostic triggers]]
- [[Check parameters]]
- [[Check tags]]
- [[Severity levels]]
- [[Migrating configuration]]

[[Documentation|← Documentation index]]
