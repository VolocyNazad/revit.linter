# Wiki writing guide

This guide covers the user documentation sources under `wiki/`. The binding rules are in the
[wiki policy](../policies/wiki.md). This guide turns them into a checklist for the work.

## What belongs in the wiki

The wiki explains what a user does in Revit Linter. Keep product internals out: project layout,
types, algorithms, release process, code-signing setup and test instructions belong in `docs/`.

Write for a Revit user, not for a contributor. A page answers a task: install the product, configure a
check, run checks, read a finding, fix it or ignore it.

## Page names and links

- One page per Markdown file. The file name without `.md` is the page name, the `[[...]]` link target
  and the F1 help target. Renaming a page requires updating every link, the `DocumentationPage`
  references in code and the solution items in `Revit.Linter.slnx`.
- English pages live in the task folders under `wiki/`; Russian pages mirror them under `wiki/ru/`.
  Edit the English page first, then its Russian counterpart.
- Use `[[Page]]` by default. Add `[[Page|Label]]` only when the sentence needs another grammatical
  form, a language name, a task phrase or the UI name of a pane.
- Do not link to a heading with `#`. Obsidian and GitHub Wiki resolve section anchors differently;
  link the page instead.
- Inside a Markdown table, escape the alias separator as `\|`.
- `wiki/Home.md` is the language selector and keeps LF line endings. The other pages use CRLF.

## Terminology

Use the terms in [GLOSSARY.md](../../GLOSSARY.md). The user-facing terms that most often go wrong:

| Write | Do not write |
| --- | --- |
| check | diagnostic, diagnostic rule |
| finding | result, finding row |
| severity | importance |
| standard | requirement |
| ignore | disable, switch off |
| **Diagnostic list**, **Warnings**, **Fix list**, **Ignore list** | pane, panel, results pane, reports pane |

The ribbon tab is **Diagnostics**. It is a tab name, not the name of one check.

In Russian, write «проверка», «замечание», «серьёзность», «стандарт» and «игнорирование». Name panes
by their UI titles: **Проверки**, **Предупреждения**, **Исправления**, **Игнорирования**.

For Revit objects and interface terms, use the localized Revit interface and the terminology of the
Revit community in that language. A Russian page uses the Russian Revit label, not an internal English
name or a literal translation. An English page uses the English Revit label. Keep the exact UI label
when the page names a control. For example:

| Russian page | Avoid |
| --- | --- |
| лист, вид, семейство, типоразмер, экземпляр | sheet, view, family, type |
| параметр, категория, спецификация | parameter, category, schedule |
| основная надпись | штамп (except parameter names such as `ADSK_Штамп*`) |
| соединитель | коннектор (except quoted product messages) |
| переопределения графики | overrides |
| связи Revit | Revit-связи |
| основной документ | хост-документ |
| объект проверки | target |

When the community has no settled Russian term, keep the English term and explain it on first use.

## Text and layout

- One paragraph per line. Do not wrap prose by hand.
- Use a list for three or more homogeneous actions, options or steps.
- Use a table when several rows share the same attributes.
- Keep exact UI labels in bold: **Run diagnostics**, **Reset widths**, **Проверки**.
- Do not add a sentence that only says F1 or the question-mark button opens the page the reader is
  already on. Keep the instruction when it opens a different page or is part of a task.
- Prefer the active voice. Write "the app lets you run the selected checks", not "the checks are run
  by the app".
- Do not call the app "the product" in Russian; write "приложение". Do not make the app run checks by
  itself: the user runs them.

## Before you finish

1. `pwsh ./scripts/Prepare-Wiki.ps1` checks unique page names, links, anchors and table pipes.
2. `powershell ./scripts/Validate-Repository.ps1` checks solution items and repository links.
3. `powershell ./scripts/Update-Changelog.ps1 -Verify` when the change adds a fragment.
4. `git diff --check` for whitespace.
5. If the change alters an interface that a screenshot shows, retake the affected language pairs into `wiki/assets/` and link them as `assets/<file>`. Obsidian shows the file; `Prepare-Wiki.ps1` writes the absolute URL into the published page, as the [wiki policy](../policies/wiki.md) requires.
6. Open both language versions and compare their structure, not their words.
