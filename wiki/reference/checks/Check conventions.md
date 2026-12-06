---
lang: en
---

> [[Documentation|Documentation index]] · Language: **English** · [[Соглашения о проверках|Русский]]

**Identifier convention:**
`SYST` — system checks, `SHRD` — shared element checks, `ARCH` — architectural checks, `DOC` — checks related to the document as a whole, `RVT` — checks driven by Revit itself.

The number has three or four digits and is unique within its prefix.

Each check's identifier must be unique

## 🏷️ Identifier Prefixes

|Prefix|Category|Discipline tag|
|:---|:---|:---|
|`SYST`|System checks for engineering systems (ducts, pipes, cable trays, electrical, plumbing)|`Systems`|
|`SHRD`|Shared element checks (families, views, levels, links)|`Shared`|
|`ARCH`|Architectural checks (rooms, walls)|`Architecture`|
|`DOC`|Document checks (starting view, etc.)|-|
|`RVT`|Checks driven by Revit itself (warnings, Performance Adviser, Purge Unused)|-|

`RVT001` and `RVT002` are document checks; `RVT003` is an element check.

The app puts the discipline tag on a built-in check. A configured rule writes it in its own `tags`, in the language of the configuration file; see [[Check tags]].

[[Documentation|← Documentation index]]
