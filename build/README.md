# Build pipeline

The separate `Revit.Linter.Build.slnx` solution contains the build pipeline. It compiles
Revit.Linter for every Revit version configured in `appsettings.json`, verifies localization
assemblies and culture fallback in each final build output, and creates one MSI per version.

Build the pipeline solution itself:

```powershell
dotnet build build/Revit.Linter.Build.slnx -c Release
```

Build all configured add-in versions:

```powershell
dotnet run --project build/Revit.Linter.Build.csproj -c Release
```

Build all configured add-in versions and create the installers:

```powershell
dotnet run --project build/Revit.Linter.Build.csproj -c Release -- pack
```

Installers are written to the configured `Build:OutputDirectory` (`output` by
default). The product version is calculated by GitVersion from Git tags. Create and
checkout an exact release tag before producing release installers:

```powershell
git tag v3.6.0
git switch --detach v3.6.0
dotnet run --project build/Revit.Linter.Build.csproj -c Release -- pack
```

> **Note:** A preview version keeps its full semantic version in the add-in and updater
> assemblies and in the installer asset name, while Windows Installer requires a numeric
> `major.minor.patch` product version. For example, build version `3.6.0-preview.1`
> produces `RevitLinter-3.6.0-preview.1.msi` with Windows Installer product version
> `3.6.0`. A version that is neither stable nor `<version>-preview.<number>` is rejected.

Stable GitHub releases are created manually by the `Publish release` workflow. Tag the
merge commit on `main` (for example, `v3.6.0`), push the commit and tag, and run the
workflow for that branch. GitVersion resolves the version from the tag; the pipeline
creates all MSI files and publishes them as release assets. Previews are published by
the `Publish preview` workflow from a `v3.6.0-preview.1` tag on a merge commit of
`preview`, with the pre-release flag set.

The stable release description is the `## [version]` section of `CHANGELOG.md`, followed
in GitHub Actions by a link to that section at the release tag. Publishing fails when
the section is missing or empty; the extracted text is also written to
`output/release-notes-<version>.md`. A preview description lists the pending fragments of
`changelog.d/` and leaves `CHANGELOG.md` untouched; its text is written to
`output/release-notes-<version>.md` as well.

The workflow delegates the complete release to ModularPipelines. The equivalent
local command (requires authenticated GitHub CLI) is:

```powershell
dotnet run --project build/Revit.Linter.Build.csproj -c Release -- publish
```

Inspect the version resolved by GitVersion without compiling the add-in:

```powershell
dotnet run --project build/Revit.Linter.Build.csproj -c Release --no-launch-profile -- version
```

To support another Revit version, add its build configuration and target
framework to `Build:Versions` in `appsettings.json`. The installer generator
already contains stable upgrade codes for Revit 2021 through 2027.
