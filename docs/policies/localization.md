# Localization policy

Paths mentioned in this policy are relative to the repository root unless a Markdown link specifies otherwise.

Read when: adding or changing a localized string, culture or resource.

User-facing text is part of the product contract. Every translatable string lives in a resource file
owned by the module that shows it, resolves through `LocalizationResourceReader`, and ships in both
supported cultures in the same change that introduces it.

## Languages and cultures

- English is the neutral resource language: the base `Type.resx` holds English text, and the
  localization project declares `<NeutralLanguage>en</NeutralLanguage>`.
- Russian is the only translated culture, shipped as `Type.ru.resx` under the parent `ru` culture. A
  regional UI culture such as `ru-RU` or `ru-KZ` resolves through its parent to `ru`; do not add a
  file for a regional variant.
- A UI culture without matching resources falls back to the neutral English resource. Keep the
  neutral file English and the Russian text in the satellite.

## Resource ownership

- A user-facing string lives in a resource file of the project that owns the feature, next to the
  type that reads it. Do not keep strings for another module.
- `Revit.Linter.Localization` aggregates the resources: it embeds every source `.resx` owned by
  feature and presenter projects, and it owns the shared vocabulary resources (severity, target
  type, report filter, help tooltips).
- `Revit.Linter.Localization` also owns `LocalizationResourceReader` and the `*Localizations`
  helpers. Consumers resolve strings through those types, not by opening a resource file or
  constructing a `ResourceManager`.

## Resource files and build

- Name the neutral resource `Type.resx` and the Russian one `Type.ru.resx`, and place both next to
  `Type.cs`. Nesting (`Type.resx` under `Type.cs`, `Type.ru.resx` under `Type.resx`) is configured
  once in the solution-root `.filenesting.json`; a new resource file or language needs no nesting
  change.
- No project lists individual `.resx` files. The root `Directory.Build.targets` removes them from
  `EmbeddedResource` and adds them as `None` for every project except `Revit.Linter.Localization`.
  `Revit.Linter.Localization` is the only project that embeds them, using wildcard item groups whose
  metadata derives the `LogicalName` from the path:
  - `src/Revit.Linter.<Module>/<Folder>/<Name>.resx` (and `Revit.Linter.Localization`'s own files) ->
    `Revit.Linter.Localization.<Module>.<Folder>.<Name>`
  - `src/Revit.Linter/Resources/<Name>.resx` -> `Revit.Linter.Localization.<Name>`
  - A satellite with the same path and `.ru.resx` keeps the neutral logical name. Adding a resource
    file therefore needs no project-file change; keep its path and class namespace in step, and
    change the path rule only together with both name helpers in the tests.
- The root `Directory.Build.targets` references `Revit.Linter.Localization.Generator` as an analyzer
  for every source project except the generator project itself. It passes all neutral `*.resx` files
  under `src` as `AdditionalFiles` and excludes `*.ru.resx`; do not add satellites or other translated
  files to the generator. The aggregation project already receives its `EmbeddedResource` items as
  `AdditionalFiles` through the `VolocyNazad.ResxAnalyzer` package target.

## Resolving strings at runtime

- Resolve user-facing strings through `LocalizationResourceReader` with the fully qualified resource
  base name, for example `Revit.Linter.Localization.<Module>.<Type>`. Use `GetString` for a required
  string, `TryGetString` when absence is meaningful and `GetAllStrings` for enumeration.
- Prefer the generated accessors over raw reader calls. Apply `[GenerateLocalizedProperties]` from
  `Revit.Linter.Localization` to the partial type whose resource file is named after the type and
  whose namespace matches the resource base name. The generator builds the base name from the class
  namespace and name, so a renamed type or resource file changes the runtime lookup.
  - On an instance type it generates one instance property per key and a nested static `Strings`
    class with the same properties, `Format<Name>` methods for keys with indexed composite-format
    placeholders, dynamic `GetString` overloads and `ResourceBaseName`. Design-time data and other
    static consumers use the nested `Strings` class.
  - On a static type it generates those members directly on the type. A feature-level
    `*Localizations` helper is an empty annotated `static partial` class; do not write its base name,
    `GetString` overload or key properties by hand.
  - Pass additional resource owner types to the same attribute when a type needs texts from more than
    one resource, for example `[GenerateLocalizedProperties(typeof(OtherViewModel))]`. The annotated
    type's own resource is searched first, then the listed types in order; the first resource that has
    a key wins. Keep the accessor in the module that owns the displayed feature instead of making one
    presenter depend on another presenter's view model.
  - Generic partial types are supported: the generator keeps the type parameters and constraints and
    derives the resource base name from the type name without type-argument arity.
  - Use a typed property for a constant key and a `Format<Name>` method for an indexed format string
    instead of `string.Format`; use `GetString(key)` only when the key is computed at runtime. Never
    hand-write a resource base name outside the generated accessor.
- The reader walks the current UI culture and each parent culture, then the invariant neutral
  resource. A missing key returns the key itself from `GetString` and `false` from `TryGetString`.
  Do not rely on the echoed key as user text. A lookup that still misses the neutral resource raises
  `LocalizationResourceReader.MissingKey` once per resource base name and key pair; the add-in host
  subscribes to it in `InitExternalApplication` and logs a warning for keys that cannot be checked on
  the build, mainly keys computed at runtime. Lookup still returns the key, so the event must not be
  used to change the fallback contract.
- `GlobalStringLocalizer` is the `IStringLocalizer<GlobalLocalizations>` implementation and delegates
  to the reader for the global resource. Do not add a parallel lookup path with its own
  `ResourceManager` or culture handling.

## User-facing names

- Revit transaction and transaction-group names are user-facing. Resolve them through
  `LocalizationResourceReader` or the owning module's `*Localizations` helper, never as hard-coded
  English text.
- A name created only by a test fixture or a benchmark is not user-facing and is exempt.
- The rule covers every transaction and transaction group a user can see or undo, including the
  temporary transactions of visualization and accent operations.

## Key and placeholder parity

- Every key in the neutral resource has the same key in the Russian resource, and the other way
  round. Add, rename or remove a key in both files in the same change.
- Each key carries the same set of placeholders in both cultures. Translate the text, not the
  placeholder names; a placeholder the translation does not use, or invents, is a parity failure.
- Keys are stable identifiers: do not translate a key, and rename it together with every consumer in
  the same change.

## Validation

- `VolocyNazad.ResxAnalyzer` runs during regular builds of `Revit.Linter.Localization` and reports
  `RESX001`-`RESX007`: missing, extra and duplicate keys, mismatched composite-format placeholders,
  empty translations, missing culture files, and satellites without a neutral resource. Keep the
  analyzer referenced by the aggregation project only.
- `Revit.Linter.Localization.Generator` also contains `LocalizationKeyAnalyzer`. It reports `LOC001`
  for a constant key that is missing from an existing resource set and `LOC002` for a constant
  resource base name that does not exist, in `LocalizationResourceReader.GetString`/`TryGetString`/
  `GetAllStrings`, generated `GetString` accessors, and generated `GetLocalizedString` calls. For an
  annotated type every resource named by the attribute is accepted as a key source. Both are build
  errors; fix the key, base name or resource file rather than suppressing them. Keys computed at
  runtime are not checked and are reported by `LocalizationResourceReader.MissingKey` when missing.
- The tests verify key and placeholder parity for every source `.resx`, derive a unique logical name
  for every source resource from its path, and load every derived neutral resource plus the `ru`
  satellite from the final published artifacts.
- `RESX008` is intentionally disabled: existing keys use both `PascalCase` and `snake_case`. Enable a
  key naming convention only as a separately planned migration that updates the existing keys and
  their consumers together.
- A localization build warning or a failing localization test is fixed in the resource files or the
  aggregation declaration; do not suppress it.

## Satellites and publishing

- Localization satellites stay outside ILRepack. `Revit.Linter.Localization.dll` is listed in
  `RepackBinariesExcludes` and its `ru/Revit.Linter.Localization.resources.dll` satellite ships next
  to it; do not fold the resources into the merged add-in or move them to another project.
- Every final ILRepack output is verified to load all declared neutral resources and the Russian
  satellite before MSI creation. A missing, misnamed or merged satellite fails the release build.
- The artifact test asserts that the published localization assembly carries `en` as its neutral
  resource language; keep `<NeutralLanguage>en</NeutralLanguage>` in the localization project.

## Adding strings

- A new user-facing string arrives with both cultures in the same change: add the key to the neutral
  `Type.resx`, add its Russian translation to `Type.ru.resx`, and update the code that consumes the
  key through the generated accessor. No project-file declaration is needed.
- Add the string to the resource of the module that shows it. Do not put feature text into the shared
  vocabulary resources or into `GlobalLocalizations`.
- A new built-in diagnostic gets its description and messages in both languages in the same change,
  as [adding a built-in diagnostic](../diagnostics/adding.md) requires.
- When a string becomes unused, remove the key from both files and every consumer in the same change.
- Design-time data resolves localized text through the reader with the same base name the view model
  uses; the full design-time rule belongs to the [presentation policy](presentation.md).

The rest of the contributor workflow is defined by the [development policy](development.md).
