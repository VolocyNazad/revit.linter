# Wiki policy

Paths mentioned in this policy are relative to the repository root unless a Markdown link specifies otherwise.

Read when: editing, adding or publishing user documentation.

The GitHub wiki is a published mirror of documentation that lives in this repository, not a
second source. It is never edited on GitHub: the next publish replaces the pages.

## Source of truth

A repository uses one of two conventions:

- **Single page**: `docs/WIKI.md` is published as `Home`.
- **Page per file**: `wiki/**/*.md` is published one page per file, named without the extension.

This repository uses **page per file**: every `wiki/**/*.md` becomes a wiki page named after the file; `scripts/Prepare-Wiki.ps1` validates the `[[Page]]` and `[[Label|Page]]` links before publishing. The script needs PowerShell 7 (`pwsh`); Windows PowerShell 5.1 lacks the path APIs it uses, and CI runs it with `pwsh`.

## Rules

- Only `main` publishes. The workflow triggers on a push to `main` and on manual dispatch, and
  refuses any other ref; `dev` and feature branches never write to the wiki.
- A wiki change starts in the source file on a feature branch, is reviewed and merged to `dev`,
  and reaches the wiki only when it lands in `main` - through a release or a back-merge.
- Do not edit the wiki in the browser. A manual page is overwritten at the next publish.
- The publish workflow is the only writer and commits as `github-actions[bot]`.
- Links to repository files are absolute `blob/main` URLs.
- The first page is created manually once; after that the workflow maintains it.
- When the wiki or its source is removed, the publish workflow is removed in the same change.

## Page conventions

- English pages live in the task-oriented folders directly under `wiki/`; Russian pages mirror that
  structure under `wiki/ru/`. Keep a page and its counterpart in step in the same change.
- `wiki/Home.md` is the language selector. Every localized page links to its counterpart and
  declares `lang: en` or `lang: ru` in YAML front matter.
- Page names must remain unique across both languages.
- Sources use Obsidian's `[[Target|Label]]` alias order. Inside Markdown tables, escape the alias
  separator as `\|`. `scripts/Prepare-Wiki.ps1` rejects malformed brackets, missing pages and
  incorrect explicit paths, and converts aliased links to GitHub Wiki's `[[Label|Target]]` order in
  a staging directory without changing the Obsidian sources.
- A link normally shows the target page name. Use an alias when the page name does not fit the
  sentence: a language switch, another grammatical form, a task phrase in a task list, or a UI name
  that reads better in the context, such as a pane named by its title.
- Do not link to a heading with `#`. Obsidian resolves the heading text, while GitHub Wiki generates
  its own anchor slug, so the same link can miss the section after publishing. Link the page instead.
- Keep shared content and navigation in Markdown.

## Images

- Store an image in `wiki/assets/`. When the screenshot shows a localized interface, keep one file per language, named `<place>-en.png` and `<place>-ru.png`, and use the file of the page's language. An image that shows the same text for both languages, such as the installer window, can serve both pages.
- Name the file after the place it shows, in lowercase kebab-case: `diagnostics-pane-en.png`, not `image1.png`.
- Reference the image from the page by its path in the vault, `assets/<file>`, for example `assets/diagnostics-pane-en.png`, so Obsidian shows it. `Prepare-Wiki.ps1` replaces that path with the absolute URL on `main` in the published page; do not write the absolute URL in the source.
- Show only the window, pane or dialog the page explains. Crop the desktop, the model and unrelated controls, and keep user names, real project names and file paths out of the image.
- When a change alters what an image shows, retake it in every language pair in the same change. A published page that shows an outdated control, label or layout is a defect.

The practical checklist is in the [wiki writing guide](../wiki/README.md).

The rest of the workflow is defined by the [development policy](development.md).
