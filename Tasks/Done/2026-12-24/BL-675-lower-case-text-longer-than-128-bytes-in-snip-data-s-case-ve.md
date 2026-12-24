---
id: BL-675
title: Lower-case text longer than 128 bytes in snip data's case verb as mlr does, in pieces
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-631]
touches: [Original/Miller/Snip.Miller.Verbs.Fields.UnitLibrary/LetterCase/WordCaser.cs, Original/Miller/Snip.Miller.Verbs.Fields.UnitTests/LetterCase/WordCaserTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-675 — Lower-case text longer than 128 bytes in snip data's case verb as mlr does, in pieces

## Goal

`snip data case -l` gives the bytes of mlr 6.24.0 for text longer than 128 bytes that holds a capital sigma.

## Context

ADR-0258. golang.org/x/text (`transform.String` and `undLowerCaser` in `cases/map.go`, v0.44.0, BSD-3-Clause, licence recorded in Documentation/Product/Upstreams/Miller.md) lower-cases in pieces of 128 bytes and starts each piece as if outside a word. Measured: 127 or 128 letters `A` and then `Σ` gives a final `σ`; 126 or 129 gives `ς`, which snip gives for all four. Title case keeps its state between pieces and matches.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only a capital sigma at one place of a long text shows it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A unit test pins `case -l` on 126 to 129 letters `A` followed by `Σ` as measured, and on a text of several hundred bytes with a sigma at a later boundary.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for every library changed.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only a capital sigma at one place of a long text shows it.
