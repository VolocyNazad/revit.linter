---
lang: en
---

> [[Documentation|Documentation index]] · Language: **English** · [[Закрепляемые панели|Русский]]

In Revit, **"Dockable panes"** are interface elements that can be freely moved, docked to the edges of the main program window, or floated (including on additional monitors). This allows you to flexibly customize your workspace to your preferences.

## Panes

| Pane | Shows | Main actions |
| --- | --- | --- |
| [[Diagnostic list pane\|Diagnostic list]] | All available checks | Enable and disable, change severity, open the rule and run the checks |
| [[Warnings pane\|Warnings]] | Findings of the selected document | Search and filter, show elements, fix, ignore and export |
| [[Fix reports pane\|Fix list]] | Applied fixes | Select an element and open the full list |
| [[Ignoring pane\|Ignore list]] | Ignored checks | Show the element, remove an entry, clear the list and refresh it |
| [[Diagnostic triggers\|Schedule]] | Configured triggers and their active state | Search and filter, toggle active state, open the rule |

## Shared table controls

All five tables share the search, column selection, view reset and saved view. The filters depend on the pane.

- The **Columns** button chooses which data columns the table shows. The row action buttons always stay visible, at least one data column stays visible, and hiding a column keeps the current sort order. The choice and the column widths are remembered per user across Revit versions. Drag the border between two headers to change a column width; when the columns no longer fit, the table scrolls sideways instead of squeezing the columns you sized.
- The **Reset table settings** button of the toolbar returns the table to its default view: it clears the search text and both search switches, enables every filter, restores the default sort order, shows every column and brings back the widths the table declares. The reset is saved, so the table opens with the default view after Revit restarts. The selected document in the Warnings and Fix list panes and the recent searches stay as they are.
- The **Filters** button opens the pane filters: the check type on the Diagnostic list, the document, severity and state on Warnings, the document on Fix list, and active or inactive relations on Triggers. The Ignore list has no filters. The number next to a filter is the number of rows it matches.
- The **Code** column sorts by the text of the code and by its numbers, so `CSTM2` comes before `CSTM10`.
- The search box has **Aa** for case matching and **ab|** for whole words. Both are off by default. Try `Wall` with **Aa** pressed, or `wall` with **ab|** pressed: the first finds only `Wall`, the second does not find `wallboard`.
- The search box remembers the last applied searches of its table and offers them below the box when you focus or click it, or start typing; only entries that match the typed text under the current **Aa** and **ab|** switches are shown. Click an entry or press **Down** or **Up** and then **Enter** to apply it, and **Esc** to close the list. Each table keeps up to 10 recent searches separately, newest first.
- The search text, the search switches, the filter choice and the sort order are remembered per table and restored when Revit starts.

[[User interface|← User interface]]

[[Documentation|← Documentation index]]
