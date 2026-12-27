# Repository guide

Paths in this document are relative to the repository root.
Read when: the solution layout, the technology stack, a build unit, a module or the release mechanics change.
For the area you touch, open its section or its [module inventory](repository/modules.md) entry; follow the [development policy](policies/development.md) alongside this guide.

## About the project

Revit.Linter is an extension for Autodesk Revit that lets users keep projects and families clean.

## Solution and structure

- `Revit.Linter.slnx` — solution
- `src/` - projects
- `tests/` - tests
- `docs/` - contributor documentation and repository policies
- `docs/testing/` - manual verification checklists for workflows that require a live Revit UI
- `installer/` - MSI installer
- `updater/` - the standalone updater (`src/`, `tests/`) with its own
  `Directory.Build.props`, `Directory.Packages.props` and `Revit.Linter.Updater.slnx`; it is not part of the root solution
- `build/` - solution building, compilation, package
- `scripts/` - repository validation, changelog composition, release verification and CI helper scripts
- `changelog.d/` - pending changelog fragments, one per change, composed into `CHANGELOG.md` when a
  release is prepared; Git does not track empty directories, so the folder exists only while a
  fragment is pending
- `output/` - artifacts after building; each project's generated XML documentation files (`*.xml`)
  and the XML documentation files of its referenced projects are placed under the `resources`
  folder of that project's output directory
- `benchmark/` - benchmarking
- `sandbox/` - a separate solution (`Revit.Linter.Sandbox.slnx`) for
  local experiments, not part of the main build/tests
- `wiki/` - user documentation published to GitHub Wiki; open this folder as an Obsidian vault (`Home.md` is the entry point)

A partial type split into companion files keeps the `Type.Suffix.cs` file name and is nested under
`Type.cs` in **Solution Explorer** automatically. Localization resources follow the same rule:
`Type.resx` nests under `Type.cs`, and the satellite `Type.ru.resx` nests under `Type.resx`.
The rules live once in the solution-root `.filenesting.json`, so a new companion or language file
needs no project-file change:

```json
{
  "dependentFileProviders": {
    "add": {
      "pathSegment": { "add": { ".*": [ ".cs", ".resx" ] } },
      "extensionToExtension": { "add": { ".resx": [ ".cs" ] } }
    }
  }
}
```

Project files do not list `.resx` files at all, and there is no explicit resource project. The root
`Directory.Build.targets` removes `.resx` from `EmbeddedResource` in the normal projects and builds
`Revit.Linter.Localization.Resources.dll` implicitly for the `Revit.Linter` scope, deriving each
`LogicalName` from the resource path (`src/Revit.Linter.<Module>/.../<Name>.resx` becomes
`Revit.Linter.Localization.<Module>....<Name>`). Adding a new resource file therefore needs no
project-file or nesting change. `Directory.Build.props` defines `LocalizationScope=Revit.Linter` and
`LocalizationNamespace=Revit.Linter.Localization`; the root localization build properties derive the
root namespace, runtime namespace (`IDotUnderstand`), resource assembly name, source folder and
repository root. The localization framework runtime and generator live in this repository under
`src/IDotUnderstand` and `src/IDotUnderstand.Generator`.

File nesting is a Visual Studio display setting, not a build rule: enable **File Nesting** (the
**Default** preset is enough) in **Solution Explorer**. Use `<DependentUpon>` only when a file's parent
cannot be inferred, for example a generated code-behind file. Split a type into companion files only
when the parts are large enough to read separately; otherwise keep the members in the file named after
the type.

## Module inventory

The projects, their responsibilities and the updater and installer mechanics are in the
[module inventory](repository/modules.md); the stable boundaries and the runtime rules are in
[architecture decisions](architecture.md).

## Technology stack

- `VolocyNazad.Revit.Sdk` (a custom MSBuild SDK, source in a separate
  repository `toolkit.revit.sdk`) + `Nice3point.Revit.Api.RevitAPI` /
  `Nice3point.Revit.Api.RevitAPIUI` (floating `$(MajorRevitVersion).*`)
- WPF with the add-in's own control styles, CommunityToolkit.Mvvm, Microsoft.Xaml.Behaviors.Wpf
- `VolocyNazad.Revit.Async`, `VolocyNazad.Revit.Context`,
  `VolocyNazad.Revit.Events`, `VolocyNazad.Revit.TransactionMemoryCache`,
  `VolocyNazad.Revit.Sugar`, `VolocyNazad.MVVM.DependencyInjection`,
  `VolocyNazad.AssemblyResolver` — packages from the `toolkit.revit.*` family of repositories
- `VolocyNazad.ValueStore` — the per-user settings value store
- `Nice3point.TUnit.Revit` — testing inside the Revit environment
- Microsoft.Extensions.* (DependencyInjection, Logging, Localization, Options, Hosting) and System.Text.Json
- English is the declared neutral resource language; Russian UI resources use parent-culture `ru`
  satellite assemblies. Global, view-model and feature-owned user-facing strings are resolved by
  `IDotUnderstand.LocalizationResourceReader` from the resource assembly
  `Revit.Linter.Localization.Resources`, discovered automatically by convention from the resource
  base name; the resource assembly stays outside ILRepack while the framework runtime assembly is
  merged into the add-in
- The in-repo localization framework projects `src/IDotUnderstand` and
  `src/IDotUnderstand.Generator` supply the runtime, Roslyn generator/analyzer and MSBuild
  integration wired by the root `Directory.Build.props` and `Directory.Build.targets`; they build the
  resource assembly implicitly for the `Revit.Linter` scope, while `Revit.Linter.Localization` holds
  the shared vocabulary accessor types
- Microsoft.CodeAnalysis.CSharp (Roslyn) — the analyzer API of the source generators
  `IDotUnderstand.Generator` and `Revit.Linter.ElementContextMenu.Generator`, which
  generates the element context menu slot commands
- `VolocyNazad.Wpf.DependencyPropertyGenerator` — the source generator behind the dependency
  properties of the behaviors, the controls, the binding proxy and the report message view. From
  `[GenerateDependencyProperty<T>]` and `[GenerateAttachedDependencyProperty<T>]` it generates the
  registration, the CLR property or the `Get`/`Set` accessors, the XML documentation and the change
  callback wiring, and it fails the build on an unusable declaration (`VDP0001`-`VDP0008`). It is an
  external package (`toolkit.wpf.dependency-properties`), not an in-repo project; the
  [presentation policy](policies/presentation.md) defines when a declaration is generated
- YamlDotNet, StringToExpression
- Serilog + Serilog.Sinks.* (Console and Debug in development, File in all builds); logs are stored
  under `%LOCALAPPDATA%\Volocy\Revit.Linter\logs\`, roll daily and at 20 MB, retain the newest 14
  files, record startup and shutdown lifecycle events, capture fatal failures, and are flushed when
  the add-in host shuts down
- ILRepack (assembly merging during publishing)
- Tests: **xunit.v3** through Microsoft.Testing.Platform (see the [testing policy](policies/testing.md))
- Localization tests validate resource key/placeholder parity, derive a unique logical resource name
  from every source `.resx` path, and load every derived resource from the excluded localization
  assembly plus its Russian satellite in each final ILRepack output before MSI creation (rules in the
  [localization policy](policies/localization.md))
- The localization integrity tests report missing, extra or duplicate keys, mismatched
  composite-format placeholders, empty translations, missing culture files, and satellites without
  a neutral resource
- Central package management via `Directory.Packages.props` (`installer/`, `build/`, `benchmark/`,
  `sandbox/` and `updater/` have their own); PolySharp and SonarAnalyzer.CSharp are
  wired in globally via `GlobalPackageReference`. The projects compile with C# 15 and PolySharp
  supplies the polyfills for the older target frameworks. Package version rules: [build and toolchain
  policy](policies/build.md).
- The SDK defines the `BEFORE<year>` and `AFTER<year>` conditional-compilation constants; their
  inclusive semantics and the boundary rule are in the [build and toolchain policy](policies/build.md).

## Code signing in local builds

Revit asks for permission to load an unsigned add-in on every start. The project sets
`SignAddinAssembly=true`, and the SDK signs a Debug build with a development code signing certificate
when one exists, so Revit trusts the publisher and stops asking after a rebuild. Release configurations
stay unsigned.

1. Run `dotnet msbuild -t:InstallCodeSigningCertificate` once. The target creates the self-signed
   certificate `CN=Revit Add-in Development` in the current user's personal store and trusts it in the
   trusted root and trusted publisher stores. Windows may ask once to confirm adding the certificate to
   the trusted root store; the private key stays in the current user's certificate store and cannot be
   exported.
2. Build any `Debug_*` configuration. The SDK's `SignAddinAssembly` target signs the assembly after
   ILRepack.

The build writes a warning and leaves the assembly unsigned when no certificate exists, so a fresh
clone and CI need no setup. `Get-AuthenticodeSignature <path to Revit.Linter.dll>` reports `Valid` for
a signed build.

To undo the setup, run `dotnet msbuild -t:RemoveCodeSigningCertificate`. The next build leaves the
add-in unsigned and Revit asks again. The certificate and signing code ships inside the SDK package;
this repository keeps no copy.

## Documentation layout

| Fact | Document |
| --- | --- |
| A user task or interface text | The English page under `wiki/`, then its `wiki/ru/` mirror |
| A rule every change follows | `docs/policies/` |
| Repository structure, build, tests and local setup | `docs/repository.md` |
| A module boundary or design decision | `docs/architecture.md` |
| A product term | `GLOSSARY.md` |
| A manual check | `docs/testing/` |
| A new built-in diagnostic | `docs/diagnostics/adding.md` |

- `AGENTS.md` links to the required repository guidance.
- `todo/` is an Obsidian vault of agreed future work that is not yet implemented; the notes are
  written in Russian, and `todo/TODO.md` is the entry point that links one note per task area.
- `GLOSSARY.md` records the product vocabulary shared by the code, the documentation and the tests.
- `docs/policies/` contains the repository policies — the rules a change must follow. The
  [policy index](policies/README.md) says what each policy covers.
- `docs/diagnostics/adding.md` describes the end-to-end workflow for adding a built-in diagnostic.
- `docs/repository.md` describes the project, repository structure and technology stack;
  the [module inventory](repository/modules.md) lists the projects and their responsibilities.
- `changelog.d/` holds the pending changelog fragments: a change adds one, and the release
  preparation composes them into `CHANGELOG.md`; the rules are in the
  [changelog policy](policies/changelog.md).
- The [changelog archive](changelog/archive.md) holds releases older than the current major version;
  `CHANGELOG.md` keeps `[Unreleased]` and the current major release line.
- `docs/architecture.md` records stable module boundaries and design decisions.
- `docs/FEATURES.md` summarizes the current product scope and compatibility contract.
- `docs/migrations/README.md` defines the migration registry: lifecycle, version window, index and entry template.
  Every user-visible breaking migration gets one numbered entry, for example
  `docs/migrations/0001-single-configuration-file.md` for the split-to-single configuration migration (`MIG-0001`).
  An entry records the versions on both sides, why the change is breaking, the user action, the data-safety
  guarantees and the cleanup checklist with the release that removes the transition.
- `wiki/Home.md` is the entry point for user documentation. Wiki pages use Obsidian-compatible links and are published to GitHub Wiki by `.github/workflows/publish-wiki.yml`.
- `wiki/getting-started/` contains installation, quick-start, and configuration setup.
- `wiki/checks/` contains the check modules and their configuration.
- `wiki/reference/` contains diagnostic and formula reference material.
- `wiki/interface/` contains the UI, panes, and ribbon-button documentation.
- `wiki/examples/` contains configuration files users can copy and edit; the welcome wizard installs the same single `diagnostics.config.yaml`. Keep the discipline `section` comment markers in pairs, and keep the English file and its `ru/` counterpart in step.
- `wiki/assets/` contains the wiki screenshots, with an English and a Russian file when the interface is localized. Pages link them as `assets/<file>`, and `Prepare-Wiki.ps1` writes the absolute URL into the published page; the [wiki policy](policies/wiki.md) defines the names and the rule to retake them when the interface changes.
- The repository front page and the published wiki reflect `main`: GitHub renders `README.md` from
  the default branch, and the wiki is published only from `main` (see the
  [wiki policy](policies/wiki.md)); a documentation change merged to `dev` becomes publicly visible
  with the next release.
- English pages live in the task-oriented folders directly under `wiki/`; Russian pages mirror that structure under `wiki/ru/`.
- Wiki page rules — unique page names, language front matter, link syntax and the publishing conversion — are
  in the [wiki policy](policies/wiki.md).

Local Obsidian settings under `wiki/.obsidian/` are ignored; the contributor vault under
`docs/.obsidian/` and the todo vault under `todo/.obsidian/` are committed, except the per-user
`workspace.json` and `hotkeys.json`. Keep shared content and navigation in Markdown.

The root solution exposes contributor documentation under `docs`, user documentation under `wiki` and
the todo vault under `todo/`, preserving their subfolder structure. When adding documentation files,
also add them as solution items, as the
[repository maintenance policy](policies/repository-maintenance.md) requires.

XML documentation rules — what a public API must document and how the strict build switch works — are
in the [documentation policy](policies/documentation.md).

## Localization validation

The root localization build targets build `Revit.Linter.Localization.Resources` implicitly for the
`Revit.Linter` scope, embedding the neutral and `ru` resources owned by presenter and feature
projects; the host and test projects copy that assembly and its satellite into their output. The
runtime and generator are the in-repo projects `src/IDotUnderstand` and
`src/IDotUnderstand.Generator`, with their generator tests in `tests/IDotUnderstand.Tests`. The
assembly layout, resource file conventions and validation rules are in the
[localization policy](policies/localization.md).

> **Note:** Existing resource keys use both `PascalCase` and `snake_case`; enable a naming convention
> only as a separately planned migration that updates existing keys and their consumers together.

The root `global.json` selects stable .NET SDK 11.0 (minimum `11.0.101`, `rollForward: latestFeature`).
CI and publishing install the SDK from this file. The SDK selection rules are in the [build and
toolchain policy](policies/build.md).

## Solution items

The root solution exposes repository-level documents and configuration under `solutionItems`, GitHub
files and maintenance scripts in matching subfolders, and documentation under `docs/`. The list is
explicit, not a filesystem glob; keep links up to date when files change. The
[repository maintenance policy](policies/repository-maintenance.md) defines the contract.

## Repository validation

`scripts/Validate-Repository.ps1` enforces the required repository documents, their navigation links,
and complete, valid Solution Items. The `.github/workflows/repository-policy.yml` workflow runs it for
pushes and pull requests. See the
[repository maintenance policy](policies/repository-maintenance.md#repository-validation).

The same workflow runs `scripts/Update-Changelog.ps1 -Verify`, which checks the pending changelog
fragments: the category directories, the file names and the content.

## Formatting

The root `.editorconfig` defines the portable formatting baseline. Repository-specific sections may
add stricter C# or analyzer-specific settings. See the
[repository maintenance policy](policies/repository-maintenance.md#formatting-baseline).

Code basics and the event-subscription lifecycle rule are in the
[development policy](policies/development.md).

## Testing

`tests/Revit.Linter.Testing` holds test doubles and helpers shared by several test projects (the
in-memory transaction cache, the document query service built over it, repository-root lookup, the
family template opening and the size table test documents). It is
a library, not a test project: it has no test framework reference and its name does not end in
`.Tests` or `.RevitTests`, so CI does not try to run it. Put a helper there only when a second test
project needs it; fixtures used by one project stay in that project, such as `DiagnosticTestBase` in
`Revit.Linter.Diagnostic.RevitTests`.

`tests/Shared` holds source files that several test projects compile directly, when a project
reference would pull the wrong framework into a headless test or a test double belongs to neither
project. The projects list them with an explicit `<Compile Include>`; `TestsConfiguration.cs` is
added to every `*.RevitTests` project by `tests/Directory.Build.props`.

Generated report formats are pinned with snapshot tests in
`Revit.Linter.DiagnosticReportExporting.Tests`. `Snapshot.Match` from `Revit.Linter.Testing` compares
the output with `Snapshots/<Class>.<Test>.verified.<ext>`; on a difference it writes a
`*.received.*` file next to it (ignored by Git) and fails. To accept an intended format change, review
the received file and rename it over the verified one in the same commit. Snapshot inputs use the
invariant culture.

`Revit.Linter.Architecture.Tests` guards the documented coupling between UI presenter projects: it
fails when a presenter project references another UI module or uses that module's view model outside
the composition points recorded in the [architecture decisions](architecture.md). The same project
guards the design-time data of the views: a view without a designer data context, a design data class
the view locator cannot resolve, a binding path the design data does not provide, or a localization key
missing from the resource file fails it.

What must be tested, on which Revit versions and how the suites are run is defined by the
[testing policy](policies/testing.md).

## Continuous integration

The CI workflow resolves its build matrix from the `Release_*` configurations of the root
`Directory.Build.props` through `scripts/Get-RevitConfigurations.ps1` and builds every configuration
on push to `main`, `dev` and `preview` and on pull requests, with `-p:TreatWarningsAsErrors=true` on
`windows-2025`. It runs projects ending in .Tests under `tests/` through
`scripts/Invoke-HeadlessTests.ps1`, which writes a TRX report per project and fails when a run
discovers no tests.

A separate job builds `build/Revit.Linter.Build.slnx` and the installer project; another builds
`updater/Revit.Linter.Updater.slnx` in `Release` and runs the headless tests under `updater/tests/`.
The `CI gate` job aggregates those jobs and is the required check; a documentation-only pull request,
whose changed files are all under `docs/` or `wiki/` or are Markdown, skips the Windows jobs and the
gate stays green. The workflow does not publish the MSI: the release publish creates it. Projects
ending in .RevitTests are compiled with the solution but require a local Revit process to run.

The `repository-policy` workflow runs `./scripts/Validate-Repository.ps1`, which also enforces the
action pins and the Revit version-matrix consistency, `./scripts/Update-Changelog.ps1 -Verify` for the
pending changelog fragments, and `./scripts/Verify-Release.ps1`, which checks
the `CHANGELOG.md` structure on every push (including `preview`) and pull request. Both workflows cancel a superseded run
for pull requests, set job timeouts and cache the NuGet packages keyed by the central package files;
every action reference in `.github/workflows/` is pinned to a full release tag such as
`actions/checkout@v7.0.1`.

Security automation lives in `.github/workflows/codeql.yml` (CodeQL for C# in build-mode none on push
to `main`, `dev` and `preview`, and weekly), `.github/workflows/dependency-review.yml` (dependency review on every
pull request) and `.github/dependabot.yml` (weekly grouped updates for GitHub Actions and NuGet, opened
against `dev`). Those workflows report findings; they are not required checks.

What CI must prove, how the Revit version matrix is covered and how a change is verified before a
release tag is defined by the [testing policy](policies/testing.md).

## Versioning and release tags

Versioning follows GitVersion in Continuous Delivery mode with patch increments: a stable release
carries exactly one `vMAJOR.MINOR.PATCH` tag on a merge commit of `main`, a preview release carries
one `vMAJOR.MINOR.PATCH-preview.<number>` tag on a merge commit of `preview`, binaries and the MSI use
the version without the `v`, and the repository publishes an installer release rather than a NuGet
package. The permanent `preview` branch mirrors `dev` and receives preview releases through
`.github/workflows/publish-preview.yml`; `.github/workflows/publish-release.yml` publishes stable
releases. The release channels, tag immutability and metadata rules are in the
[release policy](policies/releases.md); the release section of `CHANGELOG.md`, its composition and
the preview rule are in the [changelog policy](policies/changelog.md).
