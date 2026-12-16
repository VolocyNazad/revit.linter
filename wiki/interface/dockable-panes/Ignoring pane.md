---
lang: en
---

> [[Documentation|Documentation index]] · Language: **English** · [[Панель игнорирования|Русский]]

# Ignore list pane

![The Ignore list pane with ignored elements](assets/ignoring-pane-en.png)

The **Ignore list** pane shows which checks are ignored in the active document and lets you cancel an ignore. Ignoring is set for each element separately. You can also ignore a check in the whole document. Revit opens it as a tab beside the Warnings pane. The list is stored inside the model, so it travels with the file and needs no configuration.

The pane follows the active document: switching documents shows the ignore list of the other document.

## Columns

| Column | Meaning |
| --- | --- |
| **Code** | The check code the entry applies to. |
| **Scope** | **Element** — only that element is ignored; **Document** — the whole check is ignored in this document. |
| **Id** | The Revit element id, empty for an entry of the whole document. |
| **Target** | The element name, the document title, or **Deleted element** when the stored element no longer exists. |

The table controls are shared with the other panes; see [[Dockable panes]].

## Actions

| Control | Where | What it does |
| --- | --- | --- |
| **Show** | eye in the row | Selects the target of the entry in the model. It is unavailable for an entry of the whole document, for a deleted element, and in families. |
| **Remove** | trash can in the row | Cancels the ignore for that entry. The Warnings pane brings its finding back for a check that updates automatically; a check that runs only on demand returns it after the next run. The same ignore can be cancelled from the finding menu while **Show ignored** is selected in the **Filters** popup of the Warnings pane. |
| **Clear all** | toolbar | Removes every entry of the active document after a confirmation. The findings come back the same way as after **Remove**. |
| **Refresh** | toolbar | Reloads the list. |
| **Search** | toolbar | Filters the list by code and target. The **Aa** and **ab\|** buttons refine the search. The list is updated when you leave the field. |

The tool bar also carries the shared check controls (run, pause, **On active view**) and shows the title of the active document.

Entries whose elements no longer exist are dropped the next time the pane loads or reloads the list, and whenever the list is written. An entry of the whole document stays until it is removed explicitly.

> **Note:** Ignores written by Revit Linter 2.0.0 are not read by the current version. See [[Troubleshooting|Troubleshooting and logs]].

[[Dockable panes|← Dockable panes]]

[[Documentation|← Documentation index]]
