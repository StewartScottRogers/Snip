---
id: BL-785
title: Report links to nothing in snip search on Windows when standard output is a file
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-482]
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-785 — Report links to nothing in snip search on Windows when standard output is a file

## Goal

On Windows, `snip search` reports a link to nothing in a walk, and ends with 2, when standard output goes to a file, as rg 16.0.0 does.

## Context

Found by comparing in BL-482. When standard output is a file, rg asks of each walked entry whether it is that file (`path_equals` in `crates/ignore/src/walk.rs`). On Windows it opens the entry for that, so a link to nothing gives `rg: ./link: The system cannot find the file specified. (os error 2)` and exit code 2, instead of being left out without a word. On Unix the inode numbers differ, and nothing is opened. `WalkedFileFilter.IsOutput` takes such a failure as "not the output file". The walk also opens links to directories and files it may not read; measure those too.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only a link to nothing shows it, on Windows and only with the output in a file. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A unit test pins the message, its place in the order and exit code 2, as measured on the pinned rg on Windows, with one thread and with several.
- Without a redirected standard output, and on Unix, nothing changes.
- The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only a link to nothing shows it, on Windows and only with the output in a file.
