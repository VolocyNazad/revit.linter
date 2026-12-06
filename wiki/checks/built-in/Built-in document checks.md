---
lang: en
---

> [[Documentation|Documentation index]] · Language: **English** · [[Встроенные проверки документа|Русский]]

This page lists every built-in check that reads the document as a whole: the code, what it reports, its default severity and an example message.

**Identifier convention:** `DOC` — checks related to the document as a whole; `RVT` — checks driven by Revit itself (warnings, Performance Adviser, Purge Unused).

| Code       | What it reports                                 | Severity   | Example message                                                             |
| :--------- | :------------------------------------------- | :----------- | :--------------------------------------------------------------------------- |
| **DOC001** | Document has no starting view (projects only). | 💬 Message | `Document 'Проект_А.rvt' has no starting view. (10 ms)` |
| **DOC002** | Family lookup table is not referenced by any formula (family documents only). | ⚠️ Warning | `Lookup table 'Sizes' in family 'Fitting.rfa' is not referenced by any formula. (10 ms)` |
| **DOC003** | Document has no preview view (projects and families). | 💬 Message | `Document 'Model.rvt' has no preview view. (10 ms)` |
| **DOC004** | Document has several project parameters with the same name (projects only). | ⚠️ Warning | `2 project parameters share the name 'Марка'. Their definitions differ, so the Properties palette and schedules show separate fields with one name. Categories bound to more than one definition: “Стены”. (10 ms)` |
| **DOC005** | Family formula references a lookup table that is not in the family (family documents only). | ⚠️ Warning | `Formula of parameter 'L' in family 'Fitting.rfa' references lookup table 'Sizes', which is not in the family. (10 ms)` |
| **DOC006** | Family formula references a column that is not in the lookup table (family documents only). | ⚠️ Warning | `Formula of parameter 'L' in family 'Fitting.rfa' references column 'Z1', which is not in lookup table 'Sizes'. (10 ms)` |
| **DOC007** | Size lookup formula uses a table or column name that cannot be determined statically (family documents only). | 💬 Message | `The lookup table name of the formula of parameter 'L' in family 'Fitting.rfa' cannot be determined statically. The table checks cannot verify this formula; check it by hand. (10 ms)` |
| **RVT002** | Revit Performance Adviser reports a problem in the document (projects and families). | ⚠️ Warning | `Performance Adviser reported a problem in document 'Проект_А.rvt'. (10 ms)` |
| **RVT001** | Document has Revit warnings (projects only). | ⚠️ Warning | `Warnings were found in document 'Проект_А.rvt' (10 ms)` |

`DOC001` has a fix that sets the starting view. It asks the user to choose the view from a list that holds only the views Revit accepts as a starting view. Cancelling the dialog changes nothing.

`DOC002` has a fix that deletes every unused lookup table. It is offered only when every table name in formulas is a literal: a table name from a parameter can change in a project, so the family document cannot prove the table is unused. The fix asks for confirmation before changing the family.

`DOC003` has a fix that sets the preview view. It asks the user to choose the view from a list that holds only the views Revit accepts for the preview; view templates are left out. Cancelling the dialog changes nothing.

> **Note:** `DOC005` and `DOC006` read a table or column name written in the formula or supplied by a text parameter, type or instance. For an instance parameter they read the family default value; an instance can override it. They do not evaluate an expression such as `IF(...)` written inside the formula; `DOC007` reports it. An expression in a separate text parameter is read through its computed value.

---

See [[Severity levels|severity levels]] for the meaning of each result level.

[[Documentation|← Documentation index]]
