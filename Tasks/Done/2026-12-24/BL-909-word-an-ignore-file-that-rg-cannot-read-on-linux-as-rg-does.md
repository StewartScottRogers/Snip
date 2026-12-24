---
id: BL-909
title: Word an ignore file that rg cannot read on Linux as rg does in snip search
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary/FileSystemErrorText.cs, Original/Ripgrep/Snip.Ripgrep.UnitTests/FileSystemErrorTextTests.cs, Original/Ripgrep/Snip.Ripgrep.UnitTests/IgnoreFilesTests.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-909 — Word an ignore file that rg cannot read on Linux as rg does in snip search

## Goal

`snip search` words an ignore file or `.git` that cannot be read on Linux as rg does.

## Context

Measured on Linux (BL-721), exit code 0 in each:

| Case | rg 16.0.0 | `snip search` |
|---|---|---|
| `--ignore-file` names a directory | `rg: ../ig: line 1: Is a directory (os error 21)` | `rg: ../ig: Permission denied (os error 13)` |
| `--ignore-file` names a link to itself | `rg: ../ig: Symbolic link loop (os error 40)` | `rg: ../ig: Too many levels of symbolic links (os error 40)` |
| `.git` is a file that may not be read | `rg: ./.git: Permission denied (os error 13)` | nothing |

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only the words of a warning differ; exit code and results are the same. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- `snip search --files` prints rg's text in each of the three cases on Linux, in a unit test for each.
- What rg prints for the same cases on Windows is measured, and `snip search` prints that there.
- Measure-CodeQuality.ps1 passes for every library changed.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the words of a warning differ; exit code and results are the same.
