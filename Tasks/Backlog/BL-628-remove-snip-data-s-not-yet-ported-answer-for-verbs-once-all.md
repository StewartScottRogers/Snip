---
id: BL-628
title: Remove snip data's not-yet-ported answer for verbs once all 74 are ported
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-422, BL-607, BL-608, BL-609, BL-610, BL-611, BL-612, BL-613, BL-615, BL-616, BL-617, BL-619, BL-627, BL-624]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerCommand.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/MillerVerbCatalogue.cs, Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.UnitTests/FakeMillerSystem.cs, Original/Miller/Snip.Miller.UnitTests/MillerHelpTests.cs, Original/Miller/Snip.Miller.UnitTests/VerbWiring/MillerVerbCatalogueTests.cs, Documentation/Product/Upstreams/Miller.md]
requirement: none
created: 2026-12-22
completed:
---
# BL-628 — Remove snip data's not-yet-ported answer for verbs once all 74 are ported

## Goal

All 74 verbs of mlr 6.24.0 run in `snip data`, and the code that said otherwise is gone.

## Context

See ADR-0233. After the family ports, `MillerVerbCatalogue.MillerVerbNames` and the ported verbs are the same 74 names, so the unported branch in `MillerRun.ScanVerb` and `MillerHelp.HelpVerbs`, and the test seam BL-607 added for it, can go. Main flags and help topics not yet ported are BL-425 and BL-426: leave theirs.

## Acceptance criteria

- [ ] A unit test pins that the ported verbs are exactly `mlr -l`'s 74 names.
- [ ] `snip data help verb` followed by all 74 names prints mlr 6.24.0's text, compared in a run recorded under Notes.
- [ ] No verb answers "not yet ported"; `snip data nosuchverb` still gives mlr's own error, exit 1.
- [ ] `Documentation/Product/Upstreams/Miller.md` and `Snip.Miller.UnitLibrary/CLAUDE.md` name each verb's library and no unported verb or format.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-22: Created.
