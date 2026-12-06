---
lang: en
---

> [[Documentation|Documentation index]] · Language: **English** · [[Встроенные проверки элементов|Русский]]

This page lists every built-in check that reports individual Revit elements: the code, what it reports, its default severity and an example message.

| Code         | What it reports                                                                                     | Severity   | Example message                                                                     |
| :----------- | :---------------------------------------------------------------------------------------------- | :--------- | :---------------------------------------------------------------------------------- |
| **SHRD003** | Family instance is mirrored. | ⚠️ Warning | `Family instance 'Окно_Стандарт' (ID:99887) is mirrored. (12 ms)` |
| **SHRD004** | View is not placed on a sheet (projects only). | ⚠️ Warning | `View 'Разрез А-А' (ID:55443) is not placed on a sheet. (9 ms)` |
| **SHRD005** | Wall has no top constraint (projects only). | ⚠️ Warning | `Wall 'Стена_Внешняя' (ID:33221) has no top constraint. (7 ms)` |
| **SHRD006** | Line-based element has invalid placement coordinates (projects only). | ⚠️ Warning | `Line-based element 'Ось 1' (ID:77665) has invalid coordinates relative to the base point. (14 ms)` |
| **SHRD007** | Line-based element has an invalid length (projects only). | ⚠️ Warning | `Line-based element 'Балка_01' (ID:44332) has an invalid length. (11 ms)` |
| **SHRD008** | Level has an invalid elevation (projects only). | ⚠️ Warning | `Level 'Уровень 2' (ID:55667) has an invalid elevation. (5 ms)` |
| **SHRD009*** | Floor has invalid placement coordinates (projects only; Revit 2022 and later). | ⚠️ Warning | `Floor 'Плита_01' (ID:88990) has invalid coordinates relative to the base point. (13 ms)` |
| **SHRD0010** | Family instance has an invalid elevation (projects only). | ⚠️ Warning | `Family instance 'Светильник_01' (ID:22334) has an invalid elevation. (10 ms)` |
| **SHRD0011** | Project parameter is not used (projects only). | ⚠️ Warning | `Project parameter 'Заказчик_ДопПоле' (ID:44556) is not used. (8 ms)` |
| **ARCH004** | Wall has an invalid height (projects only). | ⚠️ Warning | `Wall 'Стена_Внутренняя' (ID:77889) has an invalid height. (8 ms)` |
| **ARCH005** | Wall has a multi-layer compound structure (projects only). | ⚠️ Warning | `Wall 'Стена_Внешняя' (ID:33221) has a multi-layer compound structure. (7 ms)` |
| **ARCH001** | Room is not placed (projects only). | ❌ Error | `Room 'Комната 101' (ID:11223) is not placed. (6 ms)` |
| **ARCH002** | Room is not enclosed (projects only). | ❌ Error | `Room 'Комната 102' (ID:33445) is not enclosed. (7 ms)` |
| **ARCH003** | Room is redundant (projects only). | ❌ Error | `Room 'Комната 103' (ID:55667) is redundant. (5 ms)` |
| **SYST001** | Element has unconnected connectors (projects only). | 💬 Message | `Element 'Труба-01' (ID:12345) has unconnected connectors. (15 ms)` |
| **SHRD001** | Family is not used (projects only). | 💬 Message | `Family 'Вентилятор_Старый' (ID:67890) is not used. (8 ms)` |
| **SHRD002** | Family type is not used (projects only). | 💬 Message | `Family type 'Дверь_1200x2400' (ID:11223) is not used. (6 ms)` |
| **SHRD0012** | Family instance is not associated with the nearest level (projects only). | 💬 Message | `Family instance 'Колонна_01' (ID:66778) is not associated with the nearest level. (9 ms)` |
| **SHRD0013** | Model line exists in the model. | 💬 Message | `Model line 'Линия_01' (ID:99005) exists in the model. (5 ms)` |
| **SHRD0014** | Detail line exists in the model. | 💬 Message | `Detail line 'Линия_02' (ID:99006) exists in the model. (5 ms)` |
| **SHRD0015** | Text note exists in the model. | 💬 Message | `Text note 'Примечание_01' (ID:99007) exists in the model. (5 ms)` |
| **SHRD0016** | Imported object exists in the model. | 💬 Message | `Imported object 'Импорт_01' (ID:99008) exists in the model. (5 ms)` |
| **SHRD0017** | Sheet has no placed views or schedules (projects only). | ⚠️ Warning | `Sheet 'А-101' (ID:99009) is empty. (5 ms)` |
| **SHRD0018** | View placed on a sheet has no view template (projects only). | ⚠️ Warning | `View 'Разрез Б-Б' (ID:99010) is placed on a sheet without a view template. (6 ms)` |
| **SHRD0019** | Sheet has no title block (projects only). | ❌ Error | `Sheet 'А-101' (ID:99009) has no title block. (6 ms)` |
| **SHRD0020** | Sheet has more than one title block (projects only). | ❌ Error | `Sheet 'А-101' (ID:99009) has multiple title blocks. (6 ms)` |
| **SHRD0021** | Group is nested inside another group. | ⚠️ Warning | `Group 'Группа 2' (ID:99011) is nested inside another group. (5 ms)` |
| **SHRD0022** | Material is not used. | 💬 Message | `Material 'Бетон_01' (ID:99012) is not used. (5 ms)` |
| **SHRD0023** | Profile family type is not used (projects only). | 💬 Message | `Profile type 'Профиль_01' (ID:99013) is not used. (5 ms)` |
| **SHRD0024** | Reference plane has no locked or EQ dimensions (family documents only). | 💬 Message | `Reference plane 'Опорная плоскость' (ID:99001) has no locked or EQ dimensions. (5 ms)` |
| **SHRD0025** | Family type has unfilled text parameters (family documents only). | 💬 Message | `Family 'Шкаф' (ID:99002) has unfilled type parameters: T1: Description, Model. (5 ms)` |
| **SHRD0026** | Family has duplicate types (family documents only). | ⚠️ Warning | `Family 'Шкаф' (ID:99002) has duplicate types: T1 = T2. (6 ms)` |
| **SHRD0027** | Group exists in the document. | 💬 Message | `Group 'Группа 1' (ID:99003) exists in the document. (5 ms)` |
| **SHRD0028** | Family type duplicates another type in the same family. | ⚠️ Warning | `Family type 'Дверь_1200' (ID:99004) has identical parameter values with 'Дверь_1200_2'. (6 ms)` |
| **SHRD0029** | Reference line has no locked or EQ dimensions (family documents only). | 💬 Message | `Reference line 'Вспомогательная линия' (ID:99014) has no locked or EQ dimensions. (5 ms)` |
| **RVT003** | Element is unused and Purge Unused can delete it. | 💬 Message | `Element 'Стена_01' (ID:99015) is not used and can be purged. (5 ms)` |
| **SHRD0031** | Array is associated (Group And Associate). | ⚠️ Warning | `Array 'Массив 1' (ID:99016) is associated. (5 ms)` |
| **SHRD0032** | Array has too many members (100 or more in projects, 50 or more in families). | ⚠️ Warning | `Array 'Массив 1' (ID:99016) has too many members. (5 ms)` |
| **SHRD0033** | Array is driven by a family parameter. | ⚠️ Warning | `Array 'Массив 1' (ID:99016) is driven by a parameter. (5 ms)` |
| **SHRD0034** | Radial array has too many members (50 or more in projects, 25 or more in families). | ⚠️ Warning | `Radial array 'Массив 1' (ID:99016) has too many members. (5 ms)` |
| **SHRD0035** | Level is not pinned (projects only). | ⚠️ Warning | `Level 'Уровень 2' (ID:55667) is not pinned. (5 ms)` |
| **SHRD0036** | Grid is not pinned (projects only). | ⚠️ Warning | `Grid 'Ось 1' (ID:77665) is not pinned. (5 ms)` |
| **SHRD0037** | Revit link is not pinned (projects only). | ⚠️ Warning | `Revit link 'АР' (ID:12345) is not pinned. (5 ms)` |
| **SHRD0038** | Material duplicates another material's settings under a different name. | 💬 Message | `Material 'Бетон_02' (ID:99017) duplicates material 'Бетон_01'. (5 ms)` |
| **SHRD0039** | Appearance asset is not used by any material. | 💬 Message | `Appearance asset 'Кирпич_01' (ID:99018) is not used. (5 ms)` |
| **SHRD0040** | Material uses its render appearance in shaded views and contains a texture. | 💬 Message | `Material 'Кирпич_01' (ID:99019) uses its render appearance for shaded views. (6 ms)` |
| **SHRD0041** | Graphical view has elements hidden with Hide in View (projects only). | ⚠️ Warning | `View 'Разрез А-А' (ID:55443) has 2 hidden element(s): 'Стена_01, Стена_02' (334455, 334456). (9 ms)` |
| **SHRD0042** | Link shares its workset with model elements (workshared projects only). | ⚠️ Warning | `Link 'АР' (ID:12345) is on workset 'Модель', which also holds 2 other element(s): 'Стена_01, Стена_02' (334455, 334456). (9 ms)` |
| **SHRD0043** | Parameter that labels a dimension or an array has invalid ranges or values (family documents only, preview check). | 💬 Message | `Family type 'T1' parameter 'Width': invalid values are between 0 mm and 300 mm: The dimension constraint is not satisfied. (1532 ms)` |
| **SHRD0044** | Family parameter has the same name as a project parameter bound to the family category (projects only). | ⚠️ Warning | `Family 'Дверь_01' (ID:11223) has 2 parameters named 'Марка': 1 bound in the project and the rest defined in the family. (9 ms)` |
| **SHRD0045** | Family parameter is not shared (family documents only). | 💬 Message | `Family 'Дверь_01' (ID:11223) has 2 parameters that are not shared: “Марка заказчика”, “Примечание”. (5 ms)` |
| **SHRD0046** | Family has 6 or more types beyond the default type (family documents only). | 💬 Message | `Family 'Шкаф' (ID:99002) has 24 types beyond the default type and no type catalog. Autodesk recommends a type catalog for families with 6 or more types. (6 ms)` |
| **SHRD0047** | Family keeps types that its type catalog does not list (family documents only). | ⚠️ Warning | `Family 'Шкаф' (ID:99002) has types that its type catalog 'Шкаф.txt' does not list: T1. (6 ms)` |
| **SHRD0048** | Family stores its own types and a type catalog at the same time (family documents only). | 💬 Message | `Family 'Шкаф' (ID:99002) uses its own types and the type catalog 'Шкаф.txt' at the same time (types of its own: 3, catalog types: 5). (6 ms)` |
| **SHRD0049** | Type catalog does not list every family type parameter (family documents only). | ⚠️ Warning | `Family 'Шкаф' (ID:99002): type catalog 'Шкаф.txt' does not list parameters: Height, Depth. A type loaded from the catalog keeps the default values for them. (6 ms)` |


> **Note:** **SHRD001** and **SHRD002** check projects only. In a family document a nested family or a family type is a definition, not a usage: it becomes available when the family is loaded into a project, and a Family Type parameter can select it. A type catalog keeps the types outside the family file, so the check cannot tell a type that nobody uses from one kept as a choice.


> \* `SHRD009` is available in Revit 2022 and later (`AFTER2022`).

> **Note:** For a built-in check that reports a view or a sheet (**SHRD004**, **SHRD0017**, **SHRD0018**, **SHRD0019**, **SHRD0020**, **SHRD0041**), the eye button opens that view or sheet instead of the `Revit Linter — Visualization` 3D view.

> **Note:** **SHRD0046**, **SHRD0047**, **SHRD0048** and **SHRD0049** check only a saved family file. **SHRD0047**, **SHRD0048** and **SHRD0049** read the type catalog, which sits next to the `.rfa` and has the same name with the `.txt` extension; **SHRD0046** counts the family's own types and names the catalog when there is one. **SHRD0046** never counts the type that carries the family name or has a blank name. **SHRD0047** compares every named type with the catalog, including the type named after the family; only a type with a blank name is skipped. **SHRD0048** reports only a type beyond the one Revit always keeps, because the last type of a family cannot be deleted. Its two fixes move the catalog types into the family and delete the catalog, or move the family types into the catalog and remove them from the family; both ask for confirmation first. **SHRD0049** compares the catalog with the family's type parameters that the catalog can set: instance, formula, report, read-only and built-in parameters are not required there. Its fix rewrites the catalog with the missing columns and asks for confirmation first, because the file stays changed after Undo. An unsaved family and a family opened for editing from a project are not checked.

> **Note:** **SHRD0020**'s fix keeps the first title block on the sheet and deletes the others. It asks for confirmation first and names the title block that stays.

> **Note:** **SHRD0043** is a preview check: while the preview mode is off in the pane settings, it is hidden and does not run; with the mode on, it runs only when you start the checks. It looks for parameters that label a dimension or an array and break the family when the value changes. The check restores every change, so the family keeps its state. **It does not find every fragile case yet:** a family that breaks only when two parameters change together stays clean, and a fragile range narrower than the interval between checked values can be missed.

---

See [[Severity levels|severity levels]] for the meaning of each result level.

[[Documentation|← Documentation index]]
