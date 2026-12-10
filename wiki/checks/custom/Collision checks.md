---
lang: en
---

> [[Documentation|Documentation index]] · Language: **English** · [[Проверки коллизий|Русский]]

The list and behavior of checks is defined through the single [[Configuration file|configuration file]] `diagnostics.config.yaml`. A collision check is a rule with `type: "collision"` and must be located at the [[Configuration file locations|path]] specified by the convention.

Ready-made example: [diagnostics.config.yaml](../../examples/configuration/diagnostics.config.yaml).

---

**Example configuration:**
```yml
- type: "collision"
  code: "CLSN001"
  description: "custom"
  message: "Element named '{elementName}' with identifier '{elementId}' intersects {intersection.count} element(s) '{intersection.elementNames}' with identifiers '{intersection.elementIds}'."
  severity: "Warning"
  isActive: true
  tags: ["MEP", "Coordination"]
  takeDocument: "property('Title') != '' & !property('IsFamilyDocument')"
  take: "instance and (class('Pipe') or class('Duct') or class('CableTray') or class('Conduit') or builtincategory('OST_DuctFitting') or builtincategory('OST_PipeFitting') or builtincategory('OST_CableTrayFitting') or builtincategory('OST_ConduitFitting'))"
  andTake: "instance and (class('Pipe') or class('Duct') or class('CableTray') or class('Conduit') or builtincategory('OST_DuctFitting') or builtincategory('OST_PipeFitting') or builtincategory('OST_CableTrayFitting') or builtincategory('OST_ConduitFitting'))"
  groupBy: "parameter(me, 'Комментарии')"
  visualizations:
    - name: "Locate collision"
      steps:
        - type: "OverrideElements"
          elementSets: ["Target"]
          style:
            halftone: false
            transparency: 15
            projectionLines: { color: "#A63D40", pattern: "Solid", weight: 6 }
            cutLines: { color: "#7C2D30", pattern: "Solid", weight: 8 }
            surfaceForeground: { color: "#A63D40", pattern: "SolidFill", isVisible: true }
            surfaceBackground: { color: "#E3BFB9", pattern: "SolidFill", isVisible: true }
            cutForeground: { color: "#7C2D30", pattern: "SolidFill", isVisible: true }
            cutBackground: { color: "#EFD5D1", pattern: "SolidFill", isVisible: true }
        - type: "OverrideElements"
          elementSets: ["Dependencies"]
          style:
            halftone: false
            transparency: 35
            projectionLines: { color: "#5E8261", pattern: "Solid", weight: 6 }
            cutLines: { color: "#425C43", pattern: "Solid", weight: 8 }
            surfaceForeground: { color: "#5E8261", pattern: "SolidFill", isVisible: true }
            surfaceBackground: { color: "#C6D6C6", pattern: "SolidFill", isVisible: true }
            cutForeground: { color: "#425C43", pattern: "SolidFill", isVisible: true }
            cutBackground: { color: "#DCE6DC", pattern: "SolidFill", isVisible: true }
        - type: "Show"
          elementSets: ["Target", "Dependencies"]
        - type: "Cut"
          elementSets: ["Target", "Dependencies"]
    - name: "Select collision"
      steps:
        - type: "Select"
          elementSets: ["Target", "Dependencies"]
    - name: "Isolate collision"
      steps:
        - type: "Isolate"
          elementSets: ["Target", "Dependencies"]
        - type: "Show"
          elementSets: ["Target", "Dependencies"]
    - name: "Show with filters"
      steps:
        - type: "OverrideFilter"
          elementSets: ["Target"]
          style:
            halftone: false
            transparency: 15
            projectionLines: { color: "#A07C2C", pattern: "Solid", weight: 6 }
            cutLines: { color: "#6E5620", pattern: "Solid", weight: 8 }
            surfaceForeground: { color: "#A07C2C", pattern: "SolidFill", isVisible: true }
            surfaceBackground: { color: "#E6D3AC", pattern: "SolidFill", isVisible: true }
            cutForeground: { color: "#6E5620", pattern: "SolidFill", isVisible: true }
            cutBackground: { color: "#F0E4C8", pattern: "SolidFill", isVisible: true }
        - type: "OverrideFilter"
          elementSets: ["Dependencies"]
          style:
            halftone: true
            transparency: 35
            projectionLines: { color: "#5B7FA6", pattern: "Solid", weight: 6 }
            cutLines: { color: "#3E5A78", pattern: "Solid", weight: 8 }
            surfaceForeground: { color: "#5B7FA6", pattern: "SolidFill", isVisible: true }
            surfaceBackground: { color: "#C3D2E2", pattern: "SolidFill", isVisible: true }
            cutForeground: { color: "#3E5A78", pattern: "SolidFill", isVisible: true }
            cutBackground: { color: "#DDE6F0", pattern: "SolidFill", isVisible: true }
    - name: "Test all graphics"
      steps:
        - type: "OverrideElements"
          elementSets: ["Target"]
          style:
            halftone: true
            transparency: 25
            detailLevel: "Fine"
            projectionLines: { color: "#D81B60", weight: 7 }
            cutLines: { color: "#8E24AA", weight: 9 }
            surfaceForeground: { color: "#D81B60", pattern: "SolidFill", isVisible: true }
            surfaceBackground: { color: "#F8BBD0", pattern: "SolidFill", isVisible: true }
            cutForeground: { color: "#8E24AA", pattern: "SolidFill", isVisible: true }
            cutBackground: { color: "#E1BEE7", pattern: "SolidFill", isVisible: true }
- type: "collision"
  code: "CLSN002"
...
```

---

**Parameters:**

| Field                  | Type             | Input data type | Formula return type | Purpose                                                                                                                                               |
| --------------------- | --------------- | ------------------- | -------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `takeDocument`        | string          | `string`            | `bool`                           | [[Formula syntax\|Document filtering formula]]                                                                                                 |
| `take`                | string          | `string`            | `ElementFilter`                  | [[Formula Revit\|Formula selecting the first element group]] for collision checks                                                                   |
| `andTake`             | string          | `string`            | `ElementFilter`                  | [[Formula Revit\|Formula selecting the second element group]] against which intersections are checked                                                      |
| `groupBy`             | string          | `string`            | `object`                         | [[Formula Revit\|Element grouping formula]]. Collision detection runs within groups                                                         |
| `includeLinks`          | boolean         | `bool`              | `-`                              | Whether loaded Revit links contribute read-only candidates (default: `false`) (optional)                                                      |
| `ignoreConnectedElements` | boolean   | `bool`              | `-`                              | Whether elements joined by MEP connectors, and the insulation and lining placed on them, are excluded from the check (default: `false`) (optional) |
| `ignoreNestedFamilies` | boolean     | `bool`              | `-`                              | Whether elements that belong to one placed family are excluded from the check (default: `false`) (optional)                                  |

---

## Linked models, connected elements and nested families

- Links take part only when a rule sets `includeLinks: true` (default `false`), so existing configurations behave as before.
- All loaded links participate; there is no per-link selection. Only direct links are supported, unloaded links are skipped with a warning, and findings stay on host elements: link-versus-link pairs are never checked.
- Linked hits are text-only in the report: they never enter the dependency list, so visualizations highlight the host target alone and fixes stay host-only. Linked element names appear as `Name [Link]` in `{intersection.elementNames}`.
- A link whose transform is not conformal is reported by bounding boxes only, without the solids check.
- `ignoreConnectedElements: true` skips elements joined to the target by MEP connectors together with the insulation and lining placed on those elements: they touch by design while their geometry overlaps at the joint. Insulation and lining are separate elements placed on the joined run, so they overlap the joint the same way. A joined pair that genuinely collides elsewhere is skipped as well. The flag applies to host pairs only: connectors cannot join elements across Revit links.
- When `ignoreConnectedElements` and `ignoreNestedFamilies` are both `true`, the two relations combine for one step: a connected element contributes its whole family tree, and the insulation and lining of that tree are skipped too. The relation does not chain connectors: an element connected to a connected element is still checked.
- An insulation or lining element and its host, and an insulation and a lining on the same host, are never checked against each other, whether or not the rule sets either flag: they touch by design. The check has no rule parameter for these pairs yet.
- `ignoreNestedFamilies: true` skips a pair whose elements resolve to one top-level family instance: a parent and its nested family, nested families of one parent, and any deeper pair of the same family tree. Their overlap is decided inside the family, so the pair is skipped even when it genuinely intersects. The relation comes from `FamilyInstance.SuperComponent`, not from the formulas, so it also holds when the parent is not selected by the rule. Only nested families marked as shared become separate project elements; a non-shared nested component is a part of the parent's geometry and never takes part in the check as its own element, so the flag changes results for shared nested families. The flag removes family-internal pairs only: a nested component still takes part in the check against everything else, and a third-party element that crosses a nested component can still be reported for both the component and its parent. The flag applies to host pairs only, and it has almost no effect in a family document, where a top-level nested component has no parent element. The nested component must pass `take`/`andTake` as well for the flag to make any visible difference.

The table shows what the two flags skip together. **Not checked** means the pair produces no finding.

| Situation | Only `ignoreConnectedElements` | Only `ignoreNestedFamilies` | Both flags |
| --- | --- | --- | --- |
| A pipe and a family are joined by a connector | not checked | checked | not checked |
| A family and its nested family | checked | not checked | not checked |
| A pipe is connected to a family that contains a nested family | pipe-family not checked; pipe-nested and family-nested checked | family-nested not checked; pipe-family and pipe-nested checked | all three not checked |
| The first pipe is connected to a family, and the family is connected to the second pipe | first pipe-family and family-second pipe not checked; first pipe-second pipe checked | all checked | first pipe-family and family-second pipe not checked; first pipe-second pipe checked |
| Insulation on a pipe that is connected to a family | insulation-family not checked | insulation-family checked | insulation-family not checked |
| Insulation on a nested family whose family is connected to a pipe | insulation-family and insulation-pipe checked | the same | both not checked |
| Insulation on a pipe and insulation on a family that are connected | not checked | checked | not checked |
| A pipe and a family without a connection | checked | checked | checked |

Here a pipe means any element joined by a connector, including a fitting or an accessory.

With both flags, every shared nested family of a connected element is skipped, including one far from the joint. The check cannot tell which nested element sits at the joint, so a genuine collision with a distant nested element is not reported.

## Unverified intersections

Revit does not always compute the intersection of two solids: it rejects the operation for coincident faces and edges, which is exactly the geometry of elements that only touch, such as a curtain wall abutting a wall or two walls meeting end to end. A rejected operation says nothing about an overlap, so such a pair is never reported as a collision.

- A target whose overlapping candidates could not be compared is still reported. Its message says that the intersection could not be determined, names the elements to check and explains that the elements usually only touch. The `message` of the rule does not apply to this finding, because it describes a collision.
- When the same target also has a verified collision, the finding uses the rule `message` and lists the verified elements only; the unverified pairs stay in the application log with the Revit exception.
- The log records `The solid intersection of elements ... could not be computed; the pair is reported as unverified.`, so a support case can tell a false collision from a missed one.

**Notes:**
- `takeDocument`, `take`, `andTake` and `groupBy` are compiled when the file is loaded. A rule with a formula that cannot be compiled is skipped: the configuration notification names the rule code and the rejected formula, and the application log contains the compilation exception.
- The fields shared by every rule are in [[Check parameters]]; the tag rules are in [[Check tags]].

[[Documentation|← Documentation index]]
