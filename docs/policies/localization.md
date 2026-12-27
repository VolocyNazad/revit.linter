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
- The localization framework lives in this repository as `src/IDotUnderstand` (runtime types and
  `[GenerateLocalizedProperties]` attribute in the `IDotUnderstand` namespace) and
  `src/IDotUnderstand.Generator` (the Roslyn generator and analyzer).
- The resource assembly `Revit.Linter.Localization.Resources` is built implicitly by the root
  localization build targets for the `Revit.Linter` scope: every source `.resx` owned by feature and
  presenter projects plus the shared vocabulary resources (severity, target type, report filter,
  help tooltips) are embedded into it. No explicit resource project is stored in the repository; the
  targets generate the resource-pack project and outputs under `obj` and copy the resource assembly
  and its `ru` satellite to the output of the scope builder projects.
- `Revit.Linter.Localization` is the code-only project for the shared vocabulary `*Localizations`
  helpers. It holds no `.resx` files, uses the generated accessors from `IDotUnderstand`, and is
  referenced by the modules that use the shared vocabulary. The helpers and their resources stay
  aligned by namespace and type name, even though they live in separate projects.
- Consumers resolve strings through the runtime types, not by opening a resource file or
  constructing a `ResourceManager`.

## Resource files and build

- Name the neutral resource `Type.resx` and the Russian one `Type.ru.resx`, and place both next to
  `Type.cs` for feature-owned resources. Shared vocabulary resources live in
  `src/Revit.Linter/Resources` (the host project's `Resources` folder, which maps to the
  `Revit.Linter.Localization.<Name>` base name) while their `*Localizations` helpers live in the
  code-only `Revit.Linter.Localization` project; keep the type namespace and name aligned with the
  resource base name. Nesting (`Type.resx` under `Type.cs`, `Type.ru.resx` under `Type.resx`) is
  configured once in the solution-root `.filenesting.json`; a new resource file or language needs no
  nesting change.
- No project lists individual `.resx` files and no explicit resource project exists. The root
  `Directory.Build.targets` remove `.resx` from `EmbeddedResource` in the normal projects and
  generate the implicit resource assembly for the `Revit.Linter` scope, deriving `LogicalName` from
  the path:
  - `<LocalizationSourceFolder>/<LocalizationRootNamespace>.<Module>/<Folder>/<Name>.resx` ->
    `<LocalizationNamespace>.<Module>.<Folder>.<Name>`
  - `<LocalizationSourceFolder>/<LocalizationRootNamespace>/Resources/<Name>.resx` ->
    `<LocalizationNamespace>.<Name>`
  - A satellite with the same path and `.ru.resx` keeps the neutral logical name. Adding a resource
    file therefore needs no project-file change; keep its path and class namespace in step, and
    change the path rule only together with both name helpers in the tests.
- The root `Directory.Build.props` defines
  `LocalizationScope=Revit.Linter` and `LocalizationNamespace=Revit.Linter.Localization` and derives
  `LocalizationRootNamespace=Revit.Linter`, `LocalizationRuntimeNamespace=IDotUnderstand`,
  `LocalizationAssemblyName=Revit.Linter.Localization.Resources`, `LocalizationSourceFolder=src`
  and the repository root. The host project `Revit.Linter` matches the scope and builds the
  implicit resource assembly; test projects also build it into their output because they are test
  projects. The root `Directory.Build.targets` reference the in-repo `src/IDotUnderstand` runtime
  and `src/IDotUnderstand.Generator` analyzer for the source and test projects.
- The framework generator recognizes satellites by their `CultureInfo` culture segment and reads
  only neutral resources. The implicit resource pack writes `[assembly: NeutralResourcesLanguage("en")]`
  into the generated resource assembly.

## Resolving strings at runtime

- Resolve user-facing strings through `LocalizationResourceReader` with the fully qualified resource
  base name, for example `Revit.Linter.Localization.<Module>.<Type>`. Use `GetString` for a required
  string, `TryGetString` when absence is meaningful and `GetAllStrings` for enumeration.
- Prefer the generated accessors over raw reader calls. Apply `[GenerateLocalizedProperties]` from
  `IDotUnderstand` to the partial type whose resource file is named after the type and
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
- The runtime library and the resource assembly are separate, but the host and tests use automatic
  resolution: without an explicit selection the reader checks its own assembly, loaded assemblies and
  convention candidates derived from the resource base name (for example `<Prefix>.Resources`).
  `LocalizationResourceReader.UseResourcesFrom(...)` remains available for a non-standard assembly
  name or an explicit selection. The reader caches resources per base name and culture and clears
  those caches when the selection changes.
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

- The localization integrity tests report missing, extra or duplicate keys, mismatched
  composite-format placeholders, empty values and translations, missing culture files, unsupported
  cultures, and satellites without a neutral resource for every source resource pair.
- `src/IDotUnderstand.Generator` contains `LocalizationKeyAnalyzer` and the generator validation.
  The analyzer reports `LOC001` for a constant key that is missing from an existing resource set and
  `LOC002` for a constant resource base name that does not exist. The generator reports `LOC003` for a
  key that does not produce a valid property name, `LOC004` for keys that collide on the same
  generated property name, `LOC005` for an unsupported annotated type shape and the `LOC006` warning
  for a skipped property whose generated name collides with an existing member, a generated member
  or a referenced type name. `LOC001`-`LOC005` are build errors; `LOC006` is a warning that still
  generates the property in the nested `Strings` accessor. Fix the key, base name, manual member or
  resource file rather than suppressing a diagnostic. The analyzer covers
  `LocalizationResourceReader.GetString`/`TryGetString`/`GetAllStrings`, generated `GetString`
  accessors and generated `GetLocalizedString` calls. For an annotated type every resource named by
  the attribute is accepted as a key source. Keys computed at runtime are not checked and are
  reported by `LocalizationResourceReader.MissingKey` when missing.
- The tests verify key and placeholder parity for every source `.resx`, derive a unique logical name
  for every source resource from its path, and load every derived neutral resource plus the `ru`
  satellite from the final published artifacts.
- Existing keys use both `PascalCase` and `snake_case`; a key naming convention is a separately
  planned migration that updates the existing keys and their consumers together.
- A localization build warning or a failing localization test is fixed in the resource files, the
  generated accessor annotation or the localization build targets; do not suppress it.

## Satellites and publishing

- Localization resources stay outside ILRepack. The root localization build targets append the
  implicitly generated `Revit.Linter.Localization.Resources.dll` to `RepackBinariesExcludes`, and
  the `ru/Revit.Linter.Localization.Resources.resources.dll` satellite ships next to it; do not fold
  the resources into the merged add-in or move them to another project. The framework runtime
  assembly `IDotUnderstand.dll` contains no resources or satellite and is merged into the add-in by
  ILRepack.
- Every final ILRepack output is verified to resolve the reader from the merged add-in and every
  declared neutral resource plus the Russian satellite from the resource assembly before MSI
  creation. A missing, misnamed or merged satellite fails the release build.
- The artifact test asserts that the published resources assembly carries `en` as its neutral
  resource language; the implicit resource build sets it on the resource assembly.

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
