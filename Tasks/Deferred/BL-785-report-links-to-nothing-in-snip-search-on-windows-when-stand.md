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
completed:
---
# BL-785 — Report links to nothing in snip search on Windows when standard output is a file

## Goal

On Windows, `snip search` reports a link to nothing in a walk, and ends with 2, when standard output goes to a file, as rg 16.0.0 does.

## Context

Found by comparing in BL-482. When standard output is a file, rg asks of each walked entry whether it is that file (`path_equals` in `crates/ignore/src/walk.rs`). On Windows it opens the entry for that, so a link to nothing gives `rg: ./link: The system cannot find the file specified. (os error 2)` and exit code 2, instead of being left out without a word. On Unix the inode numbers differ, and nothing is opened. `WalkedFileFilter.IsOutput` takes such a failure as "not the output file". The walk also opens links to directories and files it may not read; measure those too.

## Acceptance criteria

- [ ] A unit test pins the message, its place in the order and exit code 2, as measured on the pinned rg on Windows, with one thread and with several.
- [ ] Without a redirected standard output, and on Unix, nothing changes.
- [ ] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
