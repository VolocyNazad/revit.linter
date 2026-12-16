# Modern syntax policy

Paths mentioned in this policy are relative to the repository root unless a Markdown link specifies otherwise.

Read when: writing or reviewing C# code.

Prefer current C# syntax when every target framework of the project supports it, it reads clearer and it needs no new dependency. An older form is allowed only for a supported target or a clarity reason.

## Rules

- Use the language version and polyfills from the [build and toolchain policy](build.md). Use collection expressions, primary constructors, target-typed `new`, pattern matching, switch expressions and other current forms where the target supports them.
- `.editorconfig` owns the exact style options, as the [repository maintenance policy](repository-maintenance.md) requires.
- Do not keep an older form in new or touched code without a reason.
- Do not use syntax that fails on a supported target: use the explicit equivalent and comment the reason when it is not obvious. The [testing policy](testing.md) owns the supported versions.
- Do not rewrite untouched code or mix a syntax-only rewrite with a behaviour change.

## Review

Check new and touched code against these rules. The compiler and analyzers enforce target availability and warnings.

The rest of the contributor workflow is defined by the [development policy](development.md).
