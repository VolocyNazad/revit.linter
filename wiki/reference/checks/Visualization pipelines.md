---
lang: en
---

> [[Documentation|Documentation index]] · Language: **English** · [[Пайплайны визуализации|Русский]]

# Visualization pipelines

An element check can declare several named visualization pipelines. The eye button runs the only pipeline directly or opens a menu when there are several. Steps run from top to bottom. When the visualization ends, every applied step is restored in reverse order.

```yaml
visualizations:
  - name: "Show and select"
    steps:
      - type: "Show"
        elementSets: ["Target"]
      - type: "Select"
        elementSets: ["Target"]
```

`name` is required and must not be empty. `steps` is a required non-empty sequence. A check without `visualizations` receives the default `Show and select` pipeline.

## Element sets

`elementSets` selects named groups supplied by the check. An omitted or empty list combines every available group. Unknown names stop the pipeline with a configuration error.

A built-in check names only `Target` in its `Select` step, so its visualization selects the finding target and leaves `Dependencies` unselected. The other steps of built-in pipelines leave the list empty and take every set.

| Key | Meaning |
| --- | --- |
| `Target` | Elements that directly produced the finding. |
| `Dependencies` | Related elements that explain the finding, including the other side of a collision. |

## Steps

| `type` | Required fields | Effect and rollback |
| --- | --- | --- |
| `Show` | none | Zooms to the elements in the current view without opening another view; restores the previous zoom rectangle. |
| `Select` | none | Selects the elements; restores the previous selection. |
| `Isolate` | none | Temporarily isolates the elements; disables the isolation on rollback. The reference state clears a temporary isolation in the view before the steps run, and Revit offers no way to restore it. |
| `Cut` | none | Fits a 3D section box to the elements; restores the previous box and its active state. |
| `OverrideElements` | `style` | Applies per-element view overrides; restores each element's previous overrides. |
| `OverrideFilter` | `style` | Creates a temporary `SelectionFilterElement`; removes only that filter on rollback. |
| `DetailLevel` | `detailLevel` | Sets the view detail level; restores the previous level. |
| `DisplayStyle` | `displayStyle` | Sets the view display style; restores the previous style. |
| `SetCategoryVisibility` | `categories`; optional `mode` | `onlyVisible` (the default) shows the listed categories and hides every other hideable category; `onlyHidden` hides the listed categories and shows the rest; `show` and `hide` change only the listed categories. Every listed category brings its subcategories, including the line styles under `Lines` and the materials under `Materials`, so list the parent when the pipeline needs them. Rollback restores the previous visibility of every category it changed. It composes with an `Isolate` step of the same pipeline. |

`style` is invalid on `Show`, `Select`, `Isolate`, and `Cut`. It is required on both override steps. `style` and `elementSets` are invalid on `DetailLevel` and `DisplayStyle`: view steps address the whole view. `style` and `elementSets` are invalid on `SetCategoryVisibility`: it takes `categories`, a list of `BuiltInCategory` names such as `OST_Walls`, matched case-insensitively, and an optional `mode`. `mode` accepts `onlyVisible` (the default; `only` is accepted as an alias), `onlyHidden`, `show` or `hide`, and is invalid on every other step. Categories absent from the document are ignored.

`detailLevel` accepts `Coarse`, `Medium` or `Fine`. `displayStyle` accepts `Wireframe`, `HLR`, `Shading`, `ShadingWithEdges`, `Rendering`, `Realistic`, `FlatColors`, `RealisticWithEdges` and `Textures` (`Textures` needs Revit 2024 or later). Names are matched case-insensitively. A view without the requested setting fails the step; completed steps roll back as usual.

```yaml
- type: "DetailLevel"
  detailLevel: "Fine"
- type: "DisplayStyle"
  displayStyle: "Shading"
- type: "SetCategoryVisibility"
  categories: ["OST_Walls", "OST_Floors"]
- type: "SetCategoryVisibility"
  categories: ["OST_VolumeOfInterest"]
  mode: "hide"
- type: "SetCategoryVisibility"
  categories: ["OST_Grids"]
  mode: "show"
```

## Graphics style

Every property is optional. An omitted property preserves the corresponding Revit setting.

| Property | Type and range |
| --- | --- |
| `halftone` | `true` or `false` |
| `transparency` | integer from `0` (opaque) to `100` (transparent) |
| `detailLevel` | `Coarse`, `Medium`, or `Fine` |
| `projectionLines`, `cutLines` | line style |
| `surfaceForeground`, `surfaceBackground`, `cutForeground`, `cutBackground` | pattern style |

A line style supports `color` in `#RRGGBB` format, `pattern` by Revit line-pattern name (`Solid` selects a solid line), and `weight` from `1` to `16`.

A pattern style supports `color` in `#RRGGBB` format, `pattern` by Revit fill-pattern name (`SolidFill` selects the document's solid fill), and `isVisible`. Pattern names are matched case-insensitively in the current document; a missing pattern stops the visualization and rolls back completed steps.

```yaml
style:
  halftone: false
  transparency: 25
  detailLevel: "Fine"
  projectionLines:
    color: "#A63D40"
    pattern: "Solid"
    weight: 6
  cutLines:
    color: "#7C2D30"
    weight: 8
  surfaceForeground:
    color: "#A63D40"
    pattern: "SolidFill"
    isVisible: true
  surfaceBackground:
    color: "#E3BFB9"
    pattern: "SolidFill"
    isVisible: true
  cutForeground:
    color: "#7C2D30"
    pattern: "SolidFill"
    isVisible: true
  cutBackground:
    color: "#EFD5D1"
    pattern: "SolidFill"
    isVisible: true
```

## Complete collision example

```yaml
visualizations:
  - name: "Collision: both sides"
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

  - name: "Collision through filters"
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
      - type: "Isolate"
        elementSets: ["Target", "Dependencies"]
      - type: "Select"
        elementSets: ["Target"]
```

Only one pipeline is active at a time. Starting another pipeline first restores the active one. The visualization stays applied while you edit or draw in the model and switch views or documents, so you can keep working with the finding on screen. It is restored when you click the eye again, start another visualization, clear or close the report, save or synchronize the document, delete the target, or close the document.

> **Note:** The eye button is a toggle for the active pipeline and finding. If the visualization is applied but its view is not on screen, the click brings that view back. If the view is on screen, the click restores the recorded state. Every applied pipeline opens the visualization view, because the finding is not visible without it; a pipeline that only selects elements also opens the view. `Show` changes the view framing; it does not promise keyboard focus for the Warnings pane or the Revit canvas.

> **Note:** Undoing the visualization's view changes in Revit clears the eye: the app notices that the undo changed its three-dimensional view and restores the active state. Undoing a model edit leaves the visualization applied.

> **Note:** A pipeline is skipped when its report document is closed, invalid, or not currently active. If a later step fails, completed steps are restored in reverse order. An unexpected restoration failure is retained for a later retry and written to the application log. Two cases count as restored, with a warning in the log: the objects to restore were deleted or their creation was undone, or Revit refuses the change because the view no longer allows it, for example when a view template started to control the detail level. In the second case the view keeps what the step could not return, and the next show resets it to the reference state.

> **Note:** The app reuses one 3D view named `Revit Linter — Visualization` per project. It opens with fine detail and shaded display so the configured colours and geometry read clearly; the `DetailLevel` and `DisplayStyle` steps can change both. The built-in `Cut, show and select` and `Show and select` pipelines hide the Scope Boxes category; a configured pipeline can do the same. Steps run in the order you declare them.

> **Note:** The visualization view starts every show from a reference state: no view template, fine detail, shaded display, no section box, no view filters, and all categories and their subcategories visible. Revit's Temporary View Properties mode discards the view changes made while a visualization is shown; the pipeline sessions still remove the isolation it applied, return the element overrides and delete its temporary filter. Hiding a visualization returns the view to that reference state. Model edits and new elements stay. The app returns the view to the reference state before it saves or synchronizes the document, so the colours and the temporary filter are not written to the file or the central model.

> **Note:** In a workshared model the app does not change a visualization view owned by another user. Applying a visualization to such a view stops with an error, the application log names the owner, and the view and the model stay as they were.

> **Note:** When a live check recreates the row of a changed target, the eye stays active on the new row. If a live check no longer finds the finding, the app restores the visualization. A check that runs only on request keeps the visualization until you run the check again.

> **Note:** When a built-in check reports a view or a sheet, the eye button opens the found view or sheet instead of switching to the `Revit Linter — Visualization` 3D view. This covers findings such as an unplaced view, a view without a template, an empty sheet or a view with hidden elements, and any built-in check that later starts reporting views. Only built-in checks behave this way; a configured rule keeps the visualizations it declares.

[[Documentation|← Documentation index]]
