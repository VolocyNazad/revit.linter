## Summary

<!-- Merge a finished change from main back into dev. Name what landed on main: a release, a
     hotfix or a repository process change. -->

## Branch

- [ ] The change is already merged into `main` and, when it was a release or hotfix, tagged there.
- [ ] The pull request targets `dev` and carries the change from `main` back into the integration
  branch, as the [branching policy](../../docs/policies/branching.md) requires.
- [ ] `dev` is not changed by a direct push.

## Merge

- [ ] `## [Unreleased]` is empty on both `main` and `dev`.
- [ ] The fragments deleted on the release or hotfix branch are deleted on `dev` too, and a
  fragment written on `dev` after the branch was cut survives the merge, as the
  [changelog policy](../../docs/policies/changelog.md) requires.
- [ ] Repository process and documentation changes from `main` are kept and do not roll back newer
  `dev` rules; conflicts are resolved in favour of the newer `dev` text where it supersedes `main`.
- [ ] `dev` stays buildable after the merge.

## Checklist

The [pull request policy](../../docs/policies/pull-requests.md) defines the full checklist.

- [ ] Build and tests for the affected projects pass, with no new compiler or analyzer warnings.
- [ ] `./scripts/Validate-Repository.ps1` passes after changing repository-level
  files, documentation or the solution.
