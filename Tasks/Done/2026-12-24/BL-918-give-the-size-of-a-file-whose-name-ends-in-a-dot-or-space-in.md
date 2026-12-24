---
id: BL-918
title: Give the size of a file whose name ends in a dot or space in snip disk on Windows as gdu does
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary, Original/Gdu/Snip.Gdu.Scanner.UnitTests]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-918 — Give the size of a file whose name ends in a dot or space in snip disk on Windows as gdu does

## Goal

`snip disk` on Windows gives a file whose name ends in a dot or space the size that the pinned gdu gives it.

## Context

Measured in BL-904 with the pinned gdu on Windows. The fixture has, made by `\\?\` paths: `a` (empty, 2001) beside `a.` (4 bytes, 2010), `b` (4 bytes, 2010) beside `b␠` (empty, 2001), and folders `e` (holds `one`) beside `e␠` (holds `two`). `␠` stands for a space at the end of a name.

| Arguments | gdu | snip disk |
|---|---|---|
| `-n -p .` | `b␠` 4 B, `b` 4 B, `a.` 0 B, `a` 0 B | `b` 4 B, `a.` 4 B, `b␠` 0 B, `a` 0 B |
| `-n -p -C .` | the same sizes | the same sizes as above |

With `-a` both agree on the true sizes. Without it gdu opens each file by name and Windows opens the neighbour, so here gdu is wrong and `snip disk` right. Decide between gdu's bytes and a recorded difference in `KnownDifferences.txt`.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: gdu's own sizes are the wrong ones here. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A differential test on Windows compares both rows with the pinned gdu, or `KnownDifferences.txt` and an ADR record why they differ.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): gdu's own sizes are the wrong ones here.
