# Branching policy

Paths mentioned in this policy are relative to the repository root unless a Markdown link specifies otherwise.

Read when: creating a branch, choosing its base branch or merging.

The repository follows [Git Flow](https://nvie.com/posts/a-successful-git-branching-model/).
`main` always reflects a released state, `dev` integrates the changes for the next
release, `preview` mirrors `dev` for preview releases, and every other branch is short-lived.
Branch names, base branches and merge targets are a contract.

## Branches

| Branch | Created from | Merged into | Lifetime | Purpose |
| --- | --- | --- | --- | --- |
| `main` | - | - | permanent | Released state; every commit is a release and carries a stable version tag. |
| `dev` | `main` | - | permanent | Integration branch: the state of the next release. |
| `preview` | `dev` | - | permanent | Mirror of `dev` for preview releases; every preview release is tagged on a merge commit here. |
| `feature/<ticket>-<slug>` | `dev` | `dev` | days | New behaviour. |
| `fix/<ticket>-<slug>` | `dev` | `dev` | days | Defect that is not urgent in production. |
| `chore/<slug>` | `dev` (or `main` for a repository-wide process change) | `dev` (or `main`, then back into `dev`) | days | Repository maintenance: ignore files, tooling, scripts, configuration and process rules. |
| `release/<version>` | `dev` | `main` and `dev` | hours | Release preparation: changelog, final fixes. |
| `hotfix/<slug>` | `main` | `main` and `dev` | hours | Urgent production defect. |

`<ticket>` is the issue number when the repository has an issue tracker and is omitted
otherwise. `<slug>` is a short lowercase kebab-case description, for example
`feature/123-parameter-dependency-creator`, `fix/207-null-selection` or
`hotfix/shared-parameter-rebind`. A `chore/` branch carries no ticket, so its name is only
`chore/<slug>` such as `chore/rider-ignore-files`. No other prefixes (`bugfix/`, `topic/`,
`wip/`).

A branch name is a label for people, not a version source: do not put a version number in a
`feature/`, `fix/`, `chore/`, `refactor/` or `hotfix/` name. A hotfix may outlive one version
attempt, and the version is fixed in the changelog section and the tag
([release policy](releases.md)). The only exception is `release/<version>`, which names the target
release being prepared; if the target changes while the branch is open, rename the branch or cut a
new one from the current `dev` before merging into `main`.

A documentation-only change — `README.md`, a policy or guide under `docs/`, or a page in
`wiki/` — is repository maintenance: it uses a `chore/<slug>` branch, targets `dev`, and its
commits use the `docs` type ([commit message policy](commits.md)). There is no separate `docs/`
branch prefix. Build, test and manual Revit checklist items are not applicable to such a pull
request, as the [pull request policy](pull-requests.md#documentation-only-changes) describes.

A repository-wide process or automation change that must apply to `main` before the next release
— for example a change to the branch contract, the release workflows or the pull request templates
— is a `chore/<slug>` branch cut from `main`. It is merged into `main` and then back-merged into
`dev` with a pull request from `main`, so both permanent branches carry the new rules; newer `dev`
documentation is not rolled back by that back-merge.

`main`, `dev` and `preview` are permanent; every other branch is deleted after it is merged,
locally and on the remote.

## Rules

- Never commit to `main`, `dev` or `preview` directly. The permanent branches are protected: a change
  arrives only through a pull request that passes review and CI.
- Merge with a merge commit (`--no-ff`), not with squash or rebase. The merge commit
  keeps the branch as one unit, so `git revert -m 1 <merge>` reverts the whole change.
  In the GitHub interface choose **Create a merge commit**.
- Keep one topic per branch. A branch that grows into a second unrelated change is
  split before review.
- Update a branch by merging its target branch into it. Do not rebase a branch that has
  been pushed and reviewed, and never force-push `main` or `dev`.
- Commit messages follow Conventional Commits, as described in the
  [commit message policy](commits.md).
- `dev` stays buildable. A change that breaks the build or the tests is fixed or
  reverted immediately, not at the end of the release.
- Add the changelog fragment under `changelog.d/` as the [changelog policy](changelog.md)
  requires, in the same branch as the change.

## Feature and fix branches

```powershell
git switch dev
git pull --ff-only
git switch -c feature/123-parameter-dependency-creator
# work and commit
git push -u origin feature/123-parameter-dependency-creator
```

A branch created from `origin/dev` also takes `origin/dev` as its upstream. A plain `git push` then
writes to `dev`, not to the new branch. Push the branch explicitly the first time and check the
tracking line:

```powershell
git push -u origin HEAD
git status -sb
```

The status line must name `origin/<branch>`, not `origin/dev`.

Open a pull request into `dev` and merge it with a merge commit. Then delete the branch:

```powershell
git branch -d feature/123-parameter-dependency-creator
git push origin --delete feature/123-parameter-dependency-creator
```

`fix/` branches work the same way and differ only in intent. `chore/` branches use the
same flow for repository maintenance; the commit type is `chore`, as the
[commit message policy](commits.md) defines.

## Accidental commit on dev

`main`, `dev` and `preview` reject force-pushes. When a commit reaches a permanent branch directly, repair it with a revert,
not with a reset.

1. Create a branch from the pushed `dev` tip, revert the commits that should not be there and open a
   pull request into `dev`.
2. Merge the revert with a merge commit. `dev` gets its previous content back, but the reverted
   commits stay in history.
3. Reapply the original work branch on the restored `dev`: rebase it, or cherry-pick its commits, so
   the branch has new commits again.
4. Force-push only the work branch, then open its pull request.

## Preview branch and preview releases

`preview` is a permanent mirror of `dev`. It has no commits of its own: its content is always the
content of `dev` plus the merge commits that carry preview tags. A preview release:

1. Synchronizes `preview` with `dev` through a pull request `dev → preview` merged with a merge
   commit (`--no-ff`). The pull request carries no changelog or version changes of its own; the
   fragments in `changelog.d/` and `CHANGELOG.md` stay exactly as they are on `dev`.
2. Tags the merge commit on `preview` with `v<X.Y.Z>-preview.<N>`, where `X.Y.Z` is the target
   stable version and `N` starts at 1 for that target version and increases for every further
   preview of it. The tag is never placed on `dev` or `main`.
3. Publishes the preview from the `Publish preview` workflow started manually for the `preview`
   branch, as the [release policy](releases.md) describes.
4. Never creates a `CHANGELOG.md` release section. The fragments stay in `changelog.d/` until the
   stable release.

Because the preview tag sits on a merge commit that is only in `preview`, preview tags do not
enter the history of `dev` or `main`. Do not merge `preview` into `dev`: it carries no content that
`dev` does not already have. Keep `preview` synchronized after every stable release or hotfix by
merging `dev → preview` once `dev` has received the back-merge.

## Release branches

A release branch is cut when `dev` contains everything that should ship. When only part of `dev`
has been tested in preview, the release can instead be cut from the `dev` commit that was merged
into the last preview; that commit is the second parent of the preview merge commit, and the later
`dev` changes stay in `dev` for the next release. Anything in `dev` that must never ship is reverted
on `dev` by its own pull request before the release branch is cut.

1. Create `release/<version>` from `dev` (or from the last previewed `dev` commit as above).
2. Prepare the release in it: compose the changelog section with
   `./scripts/Update-Changelog.ps1 -Compose`, edit the collected entries and close the section
   with `-Finalize <version>`, as described in the [changelog policy](changelog.md). Only fixes are
   allowed here; new features wait for the next release.
3. Open a pull request into `main` and merge it with a merge commit.
4. Tag the merge commit on `main` with the release version and push the tag. The publish
   workflow requires exactly one stable tag on the selected commit and refuses to run
   without it.
5. Merge `release/<version>` back into `dev` (or open a `main → dev` pull request after the
   release merge into `main`), which also carries the deleted fragments, then delete the branch.
6. Synchronize `preview` from `dev` with a pull request `dev → preview`, so the mirror follows the
   released `dev`.

## Hotfix branches

A hotfix is the only way to change `main` outside a release.

1. Create `hotfix/<slug>` from `main`.
2. Fix the defect, add the changelog fragment, and compose and finalize the section as the
   [changelog policy](changelog.md) requires.
3. Open a pull request into `main`, merge it, tag the merge commit, publish.
4. Merge the branch into `dev` as well, or open a `main → dev` pull request after the merge.
5. Synchronize `preview` from `dev` with a pull request `dev → preview`.
6. Delete the branch.

If a release branch is still open, merge the hotfix into it instead of `dev`; the fix
reaches `dev` when the release is finished.

Back-merging a release or hotfix into `dev` works two equivalent ways: a pull request from the
same `release/<version>` or `hotfix/<slug>` branch, or a `main → dev` pull request after the
release or hotfix is merged into `main`. In both cases merge with a merge commit, without squash
or rebase; resolve conflicts in favour of the released code and keep fragments for the next
version.

## Hotfix severity

The `Severity` field of the
[hotfix pull request template](../../.github/PULL_REQUEST_TEMPLATE/hotfix-to-main.md) records how
critical the production defect is:

| Severity | Meaning | Examples | Expected response |
| --- | --- | --- | --- |
| **S1** | Critical defect: production is broken for many users or irreversibly, work is impossible or data may be lost or corrupted. | Revit or add-in crash or hang, data loss or corruption, mass wrong diagnostic results, complete block of the main scenario. | Release the hotfix immediately out of order: keep the fix minimal, verify reproduction before and after, and run the manual Revit check; do not delay review or release. |
| **S2** | Serious defect: a significant feature is broken or wrong, but a workaround exists; it affects many users or an important scenario. | Wrong result in some cases, a command or operation fails when it can be worked around manually, noticeable degradation without a complete block. | Release the hotfix in the nearest patch; the fix and a regression test are mandatory, and the timing may be agreed with the release owner. |
| **S3** | Minor defect: a local or rare case, cosmetics, inconvenience, or a simple workaround exists. | Typo or cosmetics in the UI, a rare edge case, inconvenient behaviour without data loss or a blocked workflow. | Fix it in an ordinary patch or include it in the next scheduled release; release a hotfix only when there is a separate reason not to wait. |

The author sets the severity in the hotfix pull request; the reviewer may adjust it. S1 requires
the user impact and the manual Revit check to be stated in the pull request; S2 and S3 use the
standard hotfix checks.

## Protected branches

`main`, `dev` and `preview` are protected in the repository settings:

- no direct pushes, no force-push, no deletion;
- a pull request with at least one approval is required;
- the `CI gate` check from `build-and-test` and the `repository-policy` workflow must pass;
- only maintainers merge into `main`.

Release, preview and hotfix pull requests keep the same checks but may use a single reviewer.

The rest of the contributor workflow is defined by the [development policy](development.md).
