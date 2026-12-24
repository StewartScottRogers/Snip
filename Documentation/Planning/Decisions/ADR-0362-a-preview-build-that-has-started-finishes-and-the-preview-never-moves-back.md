# ADR-0362: A preview build that has started finishes, and the preview never moves back

- Status: Accepted
- Date: 2026-12-24
- Decided by Claude under Stewart's delegation (BL-846)
- Amends: ADR-0273, whose last consequence (rerun only the newest run) is now enforced by a check

## Context

`release.yml` cancelled `master`'s build whenever a newer commit was pushed. A build waits for macOS runners, at times for
longer than the time between two merges, so on 2026-12-24 `preview` was still at a commit of 18 December: every build was
cancelled before its release job. Nothing but advice kept a rerun of an old build from putting an old `preview` back.

GitHub's documentation of `concurrency` says: one run of a group runs at a time; by default one more waits, and a newer one
cancels and replaces the one that waits, whatever `cancel-in-progress` says; and the order in which runs start is not guaranteed.

## Decision

- `cancel-in-progress` is `false` for every run. A build that has started finishes, and the newest push waits for it.
- `queue: max`, which keeps every waiting run, is not used: each would hold macOS runners for a preview soon replaced.
- The job that remakes `preview` first runs `.github/release/Test-PreviewMovesForward.ps1`. It asks GitHub where the tag is and
  passes only when the tag is absent, is at the build's own commit, or is at an ancestor of it. An older or unrelated commit, one
  that is not in the clone, or a question git could not answer fails the job, and the old preview stays.
- The same commit passes, because a rerun adds a macOS file that was missing (ADR-0273).
- A run by hand on `master` publishes nothing, as the workflow's comments always said: until now it remade `preview`. It has a
  concurrency group of its own, so it does not replace the push that waits.

## Consequences

- `preview` can be behind `master` by the length of the running build plus its own. Commits pushed in between get no preview.
- A build whose macOS jobs wait for hours holds the next one back for as long. Stewart decided on 2026-12-24 (BL-849) to leave
  that as it is for now: publishing the Windows and Linux files first would leave the macOS links dead until those files come, or
  mix the files of two commits in one release, which ADR-0273 rejected.
- A rerun uses the workflow of its own commit, so a run from before this change has no check: do not rerun one.
- If `master`'s history were ever rewritten, the check would fail until a person removes the `preview` tag.
- Runs of a `v*` tag keep their group, their gate and their steps.