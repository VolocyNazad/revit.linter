---
lang: en
---

> [[Documentation|Documentation index]] · Language: **English** · [[Проверки параметров проекта|Русский]]

The list and behavior of checks is defined through the single [[Configuration file|configuration file]] `diagnostics.config.yaml`. A project-parameter check is a rule with `type: "parameter"` and must be located at the [[Configuration file locations|path]] specified by the convention.

The report contains one message per checked parameter. When several properties of the same parameter differ from the configuration, that parameter's message lists all mismatched properties.

Ready-made example: [diagnostics.config.yaml](../../examples/configuration/diagnostics.config.yaml).

---

**Example configuration:**`
```yml
- type: "parameter"
  code: "PRMTR001"
  description: "custom"
  message: "Document named '{documentTitle}' contains invalid project parameters. Details: \n\n{details}"
  severity: "Message"
  isActive: false
  tags: ["Parameters"]
  take: "!property('IsFamilyDocument')"
  parameters:
    - guid: "dd002437-b54b-41b5-9142-71704a513ef3"
      name: "CUBE_ID"
      # Revit 2024 and newer. For Revit 2021-2023 use a BuiltInParameterGroup name such as "PG_TEXT".
      group: "autodesk.parameter.group:text-1.0.0"
      isInstance: true
      categories: ["OST_DuctCurves"]
      allowVaryBetweenGroups: true
    - guid: "2f60ce79-f71b-4b1e-9b74-7ce425cf3cec"
      name: "CUBE_Зависимости"
      group: "autodesk.parameter.group:text-1.0.0"
      isInstance: true
      categories: ["-2008000"]
      allowVaryBetweenGroups: true
    - name: "Какой-то параметр"
      group: "autodesk.parameter.group:text-1.0.0"
      isInstance: true
      categories: ["-2008000"]
      allowVaryBetweenGroups: true
- type: "parameter"
  code: "PRMTR002"
  ...
```

---

**Parameters:**

| Field                  | Type              | Input data type | Formula return type | Purpose                                                                                                            |
| --------------------- | ---------------- | ------------------- | -------------------------------- | --------------------------------------------------------------------------------------------------------------------- |
| `take`                | string           | `string`            | `bool`                           | [[Formula syntax\|Document filtering formula]]                                                              |
| `parameters`          | list           | `array`             | `-`                              | The list of project parameters to check                                                                                |

---

**Parameters (fields inside `parameters`):**

|Field|Type|Input data type|Formula return type|Purpose|
|---|---|---|---|---|
|`guid`|string|`string`|`-`|Parameter GUID|
|`name`|string|`string`|`-`|Parameter name|
|`group`|enum|`string`|`-`|Expected parameter grouping|
|`isInstance`|boolean|`bool`|`-`|Whether the parameter should be an instance parameter (true) or a type parameter (false)|
|`categories`|list|`array`|`-`|Expected list of categories the parameter applies to (by ID or built-in names)|
|`allowVaryBetweenGroups`|boolean|`bool`|`-`|Whether the parameter is allowed to vary between groups|

---

**`group` format by Revit version:**

- Revit 2021–2023: a `BuiltInParameterGroup` name such as `PG_TEXT`, or its numeric identifier.
- Revit 2024 and newer: the complete `ForgeTypeId`, for example `autodesk.parameter.group:text-1.0.0`.

The example blocks come in two spellings: the blocks for Revit 2021–2023 use the older names and the blocks for Revit 2024 and newer use the ForgeTypeId values. The [[Getting started button|welcome window]] installs the variant that matches the running Revit; a block copied by hand must match the target version. See [[Configuration examples]] for the list of blocks.

The formats are intentionally version-specific. Store each configuration in the folder for its Revit version.

**Validation on load:** each rule is checked when the file is loaded. A rule with an unknown category, a `group` that is not valid for the running Revit version, an invalid `guid`, a `take` formula that cannot be compiled, or a missing `code`, `take`, `parameters`, `name` or `categories` is skipped, and a message names the rule, the parameter and the rejected value. The other rules stay in use. Fix the file and save it to reload the rules.

---

The fields shared by every rule are in [[Check parameters]]; the tag rules are in [[Check tags]].

[[Documentation|← Documentation index]]
