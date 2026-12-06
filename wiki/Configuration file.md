---
lang: en
---

> [[Documentation|Documentation index]] · Language: **English** · [[Файл конфигурации|Русский]]

# Configuration file

Revit Linter reads every check configuration from one file per Revit version:

`Documents\Revit Linter\<year>\diagnostics.config.yaml`

The app creates the file with a comment header on first start. Two more copies are read after it, in this order:

| Location | Purpose |
| --- | --- |
| `diagnostics.config.yaml` | Your rules and settings. |
| `examples\diagnostics.config.yaml` | The example configuration installed by the welcome window. |

The managed [[Practical tour|tour]] configuration stays in `tour\practical-tour.config.yaml`; the tour installs and removes it itself.

## File structure

```yaml
# File format version for compatibility checks.
version: 2
rules:
  - type: custom
    code: "CSTM001"
    ...
```

`version` must be `2`. A file with a newer version than the running app is ignored; a file without a supported version is ignored and reported. Old `config.yaml`, `collision.config.yaml` and `parameter-element.config.yaml` files are moved into a `legacy` folder at startup and are no longer read — see [[Migrating configuration]].

## Rule types

| `type` | Target | Purpose |
| --- | --- | --- |
| `custom` | element | Your own element check. |
| `collision` | element | Compares elements with each other. |
| `parameter` | document | Checks project parameters. |
| `builtIn` | element or document | Overrides a built-in check. |

The fields of each type are described in [[User checks]], [[Collision checks]] and [[Project parameter checks]]. A `builtIn` entry contains only `code`, `isActive`, `severity` and `isHidden`; everything else is rejected.

## Common fields

Every rule shares the same fields: `type`, `code`, `description`, `message`, `severity`, `isActive`, `isHidden`, `isObsolete`, `obsoleteDescription` and `tags`. They are described in [[Check parameters]]. A built-in check without an entry uses the defaults declared in code.

## Precedence and conflicts

The rules are read in this order:

1. the user file;
2. `examples`;
3. the managed tour file.

Inside one file, rules are read from top to bottom. When two rules of the same target kind share a code, the first one wins. A configured rule never overrides a built-in check with the same code and target; the built-in check wins.

The `TOUR` code prefix is reserved for the managed practical-tour file. A rule with that prefix in any other configuration file is skipped and reported as a configuration error.

## Editing and reloading

The [[Diagnostic list pane|Diagnostic list]] writes changes made with the checkboxes and the severity list back into `diagnostics.config.yaml`. Only the affected fields change, so comments and the order of the rules are preserved. A new built-in override is appended under the `# Built-in overrides` marker at the end of the rule list.

Revit Linter watches the files and reloads them after an external edit. An invalid rule is skipped and described in a notification; the other rules stay in use. A file that is not valid YAML is treated as empty and reported.

The **Open configuration** button on a check row opens the file that declared it. For built-in checks this is the top-level `diagnostics.config.yaml`.

**Reset diagnostics to defaults** on the Diagnostic list pane resets the built-in checks to their defaults. User checks are not affected. **Reset diagnostic to defaults** in the configuration menu of a built-in row does the same for that one check. **Delete diagnostic** in the menu of an example or your own row removes the rule from its file, leaves an empty rule list when it was the last rule, and asks for confirmation.

A built-in check that appeared after your last start gets an `isActive: false` entry the first time you start the new version, so an update does not change the set of checks. Enable it from the alert above the check table or from its row. The first start of the app records the checks of that start and disables nothing.

## Related pages

- [[Check parameters]]
- [[Check tags]]
- [[Severity levels]]
- [[Migrating configuration]]

[[Documentation|← Documentation index]]
