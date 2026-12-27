## Summary

<!-- Synchronize preview with dev for a preview release. Name the target stable version and the
     preview number, for example 3.6.0-preview.1. -->

## Branch

- [ ] The source branch is `dev` and the pull request targets `preview`, as the
  [branching policy](../../docs/policies/branching.md) requires.
- [ ] `preview` stays a mirror of `dev`: this pull request carries no commits of its own and
  `CHANGELOG.md` and `changelog.d/` are not changed for the preview.
- [ ] The pull request is merged with a merge commit (`--no-ff`), so the preview tag lands on a
  commit that is not part of `dev` or `main`.
- [ ] `preview`, `dev` and `main` are not changed by a direct push.

## Release

- [ ] This preview targets the stable version the changelog fragments belong to and continues the
  numbering for that version (`vX.Y.Z-preview.1`, `-preview.2`, and so on), as the
  [release policy](../../docs/policies/releases.md) requires.
- [ ] After this pull request is merged, the merge commit is tagged `v<X.Y.Z>-preview.<N>` and the
  `Publish preview` workflow is started for `preview`.
- [ ] The pull request does not create or edit a `CHANGELOG.md` release section; the fragments stay
  in `changelog.d/` until the stable release, as the
  [changelog policy](../../docs/policies/changelog.md) requires.
- [ ] The preview release is published with the pre-release flag and is not offered by the updater.

## Checklist

The [pull request policy](../../docs/policies/pull-requests.md) defines the full checklist.

- [ ] `CI gate` and `repository-policy` pass for the pull request.
- [ ] `./scripts/Validate-Repository.ps1` passes if this pull request changes repository-level
  files, documentation or the solution.
