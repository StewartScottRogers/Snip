---
id: BL-697
title: Print Miller's name lists as a paragraph on a terminal, and port its docgen help topics
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Help.UnitLibrary, Original/Miller/Snip.Miller.Help.UnitTests, Original/Miller/Snip.Miller.UnitLibrary/MillerHelpTopics.cs, Original/Miller/Snip.Miller.UnitTests/MillerHelpTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerHelpDifferentialTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerSystem.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-697 — Print Miller's name lists as a paragraph on a terminal, and port its docgen help topics

## Goal

On a terminal, snip data -l, -f and -k print a paragraph as mlr 6.24.0 does, and its docgen topics work.

## Context

mlr prints `list-verbs`, `list-functions` and `list-keywords` one name to a line only when standard output is not a terminal; on one it prints a wrapped paragraph (`listVerbs` and the like in `pkg/terminals/help/entry.go`, `PrintWordsAsParagraph`). snip prints a name to a line always. The hidden topics `list-verbs-as-paragraph`, `list-functions-as-paragraph`, `list-keywords-as-paragraph` and `list-functions-as-table` print the same forms anywhere, so they can be compared with mlr; they answer not yet ported, exit 2.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

- 2026-12-23 (BL-698): mlr also has the hidden topics `list-flag-sections`, `print-info-for-section`, `show-help-for-section`, `show-help-for-section-via-downdash`, `show-headline-for-flag` and `show-help-for-flag`, which answer not yet ported. `MillerFlagHelp` holds their texts, but for the section names in mixed case (`Comments-in-data flags`).

Closed by BL-928 without building it, by the rule of ADR-0395: only the layout of three lists at a terminal differs, and the rest is hidden topics. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- The four hidden topics match mlr 6.24.0 in MillerHelpDifferentialTests.
- Unit tests pin that -l, -f and -k give the paragraph when the standard output seam says it is a terminal, and a name to a line when not.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Help.UnitLibrary,Snip.Miller.UnitLibrary passes every gate.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the layout of three lists at a terminal differs, and the rest is hidden topics.
