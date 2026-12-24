---
id: BL-846
title: Let a preview build finish when master moves on
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [.github/workflows/release.yml, .github/release/Test-PreviewMovesForward.ps1, DOWNLOAD.md, Documentation/Planning/Decisions/ADR-0362-a-preview-build-that-has-started-finishes-and-the-preview-never-moves-back.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-846 — Let a preview build finish when master moves on

## Goal

The rolling pre-release `preview` follows `master` even while merges come faster than the macOS jobs get a runner.

## Context

On 2026-12-24 `preview` was still at 5a21062d of 18 December, though `master` had moved five times in one shift. `release.yml` sets `cancel-in-progress` for `master`, so each merge cancels the build before it. Run 51532765611 (c6a0ad94) had passed every Windows and Linux job and was cancelled after 66 minutes, while its six macOS packing jobs and the release gate still waited for a runner.

With `cancel-in-progress: false`, GitHub lets the running build finish and keeps only the newest one waiting. Weigh that first. The `concurrency` group must still keep two builds from moving the `preview` tag at once, and an older build must never move it back. A numbered tag's release must stay as it is. Snippy waits for a build that holds `snip find --help` (BL-795).

## Acceptance criteria

- [x] A push to `master` does not cancel a release build that has started, and of several waiting ones only the newest runs.
- [x] No build can move `preview` to a commit older than the one it is at: Notes say what ensures it.
- [x] The workflow's comments say what it now does, and a release of a `v*` tag behaves as before.

## Notes

- Until this is on `master`, the coordinating session holds back merges so that one build can finish.
- `touches` widened for the check's script, its ADR and one sentence of `DOWNLOAD.md` that said every merge is built. No other task in Doing names them.
- Criterion 1: `cancel-in-progress` is `false`. GitHub's documentation says the one waiting run of a group is cancelled and replaced by a newer one even so (`queue: single`, the default). Not yet seen on GitHub: it needs two pushes to `master` that hold this workflow.
- Criterion 2: the release job runs `Test-PreviewMovesForward.ps1` just before it remakes `preview`, and fails unless the tag is absent, at the same commit or at an ancestor. Its self-test passes 12 cases (newer, same, older, unrelated, missing, unreadable origin and others) in Windows PowerShell and PowerShell 7. On a clone of the real repository it accepted `master` and the tag's own commit, and refused the tag's parent, the `gource` branch and a missing commit.
- The concurrency group lets one build run at a time, so no other build moves the tag between the check and the release.
- A rerun uses the workflow of its own commit, so a run from before this change still has no check: do not rerun one.
- A run by hand on `master` was called a dry run but remade `preview`, and would have replaced the waiting push. It now publishes nothing and has its own group.
- Criterion 3: for a `v*` tag the group's name, the gate, the conditions and the release and nuget.org steps are unchanged, and the two new steps are skipped. Read from the diff; no tag was pushed to try it.
- No workflow checker is installed here. The YAML was read with `snip data --iyaml --ojson cat`, and the release step's script with `bash -n`.
- BL-849 holds the choice whether the Windows and Linux files should wait for macOS.
## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: ca717576 eea269fd fe39de6e.
- 2026-12-24: Doing -> Done. A started preview build finishes, only the newest push waits, and a check stops preview from moving back; seen on GitHub only once this is on master.
