---
lang: en
---

> [[Documentation|Documentation index]] · Language: **English** · [[Пользовательские проверки|Русский]]

The list and behavior of checks is defined through the single [[Configuration file|configuration file]] `diagnostics.config.yaml`. A user element check is a rule with `type: "custom"` and must be located at the [[Configuration file locations|path]] specified by the convention.

Ready-made example: [diagnostics.config.yaml](../../examples/configuration/diagnostics.config.yaml).

---

**Example configuration:**
```yml
- type: "custom"
  code: "CSTM001"
  description: "custom"
  message: "For the element named '{elementName}' with identifier '{elementId}', the 'Марка' and/or 'Комментарии' parameters are incorrectly set."
  isObsolete: true
  takeDocument: "!property('IsFamilyDocument')"
  take: "instance and builtincategory('OST_Walls')"
  check: "parameter(me, 'Комментарии') == 'Ура!' & parameter(me, 'Марка') == 'Ура!'"
- type: "custom"
  code: "CSTM002"
  description: "custom"
  message: "For the element named '{elementName}' with identifier '{elementId}', the name is incorrectly set"
  severity: "Message"
  isActive: false
  isObsolete: true
  obsoleteDescription: "Some text describing the reason the check is obsolete"
  takeDocument: "true"
  take: "instance and builtincategory('OST_Walls')"
  check: "property('Name') == '1'"
  tags: ["Walls", "Naming"]
- type: "custom"
  code: "CSTM003"
  ...
```

---

**Parameters:**

| Field                  | Type              | Input data type | Formula return type | Purpose                                                                                                            |
| --------------------- | ---------------- | ------------------- | -------------------------------- | --------------------------------------------------------------------------------------------------------------------- |
| `takeDocument`        | string           | `string`            | `bool`                           | [[Formula syntax\|Document filtering formula]]                                                              |
| `take`                | string           | `string`            | `ElementFilter`                  | [[Formula Revit\|Element filtering formula]]                                                                |
| `check`               | string           | `string`            | `bool`                           | [[Formula syntax\|Element check formula]]; if the result is `true`, the element is considered valid               |
| `fixes`               | sequence         | `-`                 | `-`                              | Optional [[Fix pipelines]] offered for invalid elements. |
| `visualizations`      | sequence         | `-`                 | `-`                              | Named [[Visualization pipelines]] shown for a finding. |


---

The fields shared by every rule are in [[Check parameters]]; the tag rules are in [[Check tags]].

> **Note:** If `diagnostics.config.yaml` cannot be parsed, the whole file is treated as empty instead of keeping previously loaded rules. Revit Linter reports the configuration error in the UI and writes the exception and configuration path to the application log. A structurally invalid rule is skipped on its own and the other rules stay in use.

> **Note:** If `takeDocument`, `take`, or `check` cannot be compiled, the rule is skipped and the configuration notification names the rule code and the rejected formula; the application log contains the compilation exception. The other rules stay in use.

[[Documentation|← Documentation index]]
