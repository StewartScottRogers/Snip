---
id: BL-093
title: Port eza's git status columns into Snip.Eza.Git
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza/Snip.Eza.Git.UnitLibrary, Original/Eza/Snip.Eza.Git.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-24
---
# BL-093 — Port eza's git status columns into Snip.Eza.Git

## Goal

Snip.Eza.Git gives each entry eza 0.23.5's --git status column and each directory its --git-repos / --git-repos-no-status column, read by hand from the .git folder.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation (eza --help, man/eza.1.md, man/eza_colors.5.md). The binary decides the right answer (ADR-0002); measure before pinning output. BCL only. Eza.md holds the option, exit code and environment variable inventory. No git library and no git child process: read .git/HEAD, the index (version 2-4) and the working tree with the BCL, and compare file contents by their SHA-1 blob hashes. Tests build repositories in a temporary directory by writing .git files directly, so they stay unit tests. --git-ignore filtering belongs to Snip.Eza.Sorting; this library may expose the ignore check it needs.

## Acceptance criteria

- [x] The work was done elsewhere: BL-101 to BL-104, all in `Done`.

## Notes

- 2026-12-17 (lane 8): Split for size before any code: the object store (loose and packed objects, delta chains, refs), the index reader (v2-4), the status engine with ignore rules and directory aggregation, and the repos column together are more than one run at 100% coverage. Measured eza 0.23.5 on fixture repositories first; the measurements are in BL-102 and BL-103. Parts: BL-104 objects and refs, BL-101 index, BL-102 --git status (depends on BL-104, BL-101), BL-103 --git-repos (depends on all three). BL-097 now depends on those IDs instead of this one.

Closed by BL-928 as already done elsewhere: BL-101 to BL-104.

The criteria before that, none of them ticked:

- Each file gets eza's two-character status (staged and unstaged: new, modified, deleted, renamed, type change, ignored, conflicted, unmodified) as measured from eza 0.23.5 on fixture repositories.
- Directories get the aggregated status eza shows, and --git-repos / --git-repos-no-status give the branch name and repository state as eza does.
- Outside a repository the columns are what eza prints there (measured).
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Git.UnitLibrary passes every gate.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 2b263f57 b8ce2970 07d0d746 96d7f967.
- 2026-12-17: Doing -> Deferred. Split into BL-104, BL-101, BL-102, BL-103
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: de085490.
- 2026-12-24: Doing -> Done. No open work: done by BL-101 to BL-104 (ADR-0395, BL-928).
