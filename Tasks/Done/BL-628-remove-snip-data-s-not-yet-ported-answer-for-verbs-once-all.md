---
id: BL-628
title: Remove snip data's not-yet-ported answer for verbs once all 74 are ported
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-422, BL-629, BL-630, BL-631, BL-632, BL-633, BL-634, BL-635, BL-615, BL-616, BL-617, BL-619, BL-624]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerCommand.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/MillerVerbCatalogue.cs, Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.UnitTests/FakeMillerSystem.cs, Original/Miller/Snip.Miller.UnitTests/MillerHelpTests.cs, Original/Miller/Snip.Miller.UnitTests/VerbWiring/MillerVerbCatalogueTests.cs, Documentation/Product/Upstreams/Miller.md]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-628 — Remove snip data's not-yet-ported answer for verbs once all 74 are ported

## Goal

All 74 verbs of mlr 6.24.0 run in `snip data`, and the code that said otherwise is gone.

## Context

See ADR-0233. After the family ports, `MillerVerbCatalogue.MillerVerbNames` and the ported verbs are the same 74 names, so the unported branch in `MillerRun.ScanVerb` and `MillerHelp.HelpVerbs`, and the test seam BL-629 added for it, can go. Main flags and help topics not yet ported are BL-425 and BL-426: leave theirs.

## Acceptance criteria

- [x] BL-627 holds this task's work and criteria.

## Notes

Merged into BL-627 by BL-928, because one cause is one task (ADR-0395). Nothing was built here.

The criteria before that, none of them ticked:

- A unit test pins that the ported verbs are exactly `mlr -l`'s 74 names.
- `snip data help verb` followed by all 74 names prints mlr 6.24.0's text, compared in a run recorded under Notes.
- No verb answers "not yet ported"; `snip data nosuchverb` still gives mlr's own error, exit 1.
- `Documentation/Product/Upstreams/Miller.md` and `Snip.Miller.UnitLibrary/CLAUDE.md` name each verb's library and no unported verb or format.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.UnitLibrary passes every gate.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: 00cf668b.
- 2026-12-24: Doing -> Done. Not built: merged into BL-627 (ADR-0395, BL-928).
