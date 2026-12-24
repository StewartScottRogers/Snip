---
id: BL-846
title: Let a preview build finish when master moves on
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [.github/workflows/release.yml]
requirement: none
created: 2026-12-24
completed:
---
# BL-846 — Let a preview build finish when master moves on

## Goal

The rolling pre-release `preview` follows `master` even while merges come faster than the macOS jobs get a runner.

## Context

On 2026-12-24 `preview` was still at 5a21062d of 18 December, though `master` had moved five times in one shift. `release.yml` sets `cancel-in-progress` for `master`, so each merge cancels the build before it. Run 51532765611 (c6a0ad94) had passed every Windows and Linux job and was cancelled after 66 minutes, while its six macOS packing jobs and the release gate still waited for a runner.

With `cancel-in-progress: false`, GitHub lets the running build finish and keeps only the newest one waiting. Weigh that first. The `concurrency` group must still keep two builds from moving the `preview` tag at once, and an older build must never move it back. A numbered tag's release must stay as it is. Snippy waits for a build that holds `snip find --help` (BL-795).

## Acceptance criteria

- [ ] A push to `master` does not cancel a release build that has started, and of several waiting ones only the newest runs.
- [ ] No build can move `preview` to a commit older than the one it is at: Notes say what ensures it.
- [ ] The workflow's comments say what it now does, and a release of a `v*` tag behaves as before.

## Notes

- Until this is on `master`, the coordinating session holds back merges so that one build can finish.
## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: ca717576 eea269fd fe39de6e.
