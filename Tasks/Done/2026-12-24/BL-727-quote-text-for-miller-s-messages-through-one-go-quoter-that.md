---
id: BL-727
title: Quote text for Miller's messages through one Go quoter that knows Unicode 15
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Records.UnitLibrary/GoQuotedText.cs, Original/Miller/Snip.Miller.Records.UnitTests/GoQuotedTextTests.cs, Original/Miller/Snip.Miller.Dsl.Parser.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Parser.UnitTests/GoStringQuotingTests.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/FixedWidth, Original/Miller/Snip.Miller.Formats.UnitLibrary/Yaml/Input, Original/Miller/Snip.Miller.Formats.UnitTests/FixedWidth/GoQuotedTextTests.cs, Original/Miller/Snip.Miller.Verbs.Basic.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Basic.UnitTests/GoQuotingTests.cs, Original/Miller/Snip.Miller.Verbs.Values.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Values.UnitTests/GoQuotedTextTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/LexerErrorDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-727 — Quote text for Miller's messages through one Go quoter that knows Unicode 15

## Goal

Every message of `snip data` that quotes text as Go's `%q` does uses one quoter, which escapes the characters mlr 6.24.0's Unicode 15 tables do not know.

## Context

Found in BL-469. Four internal copies of Go's `strconv.Quote` exist in the Miller port: `GoStringQuoting` (Dsl.Parser), `GoQuotedText` (Formats, FixedWidth), `GoQuoting` (Verbs.Basic, which escapes control characters only) and `GoQuotedText` (Verbs.Values). `Snip.Miller.Records` is the library every Miller part may reference; Dsl.Parser does not reference it yet.

They ask .NET's categories, which are newer than Go's Unicode 15. Measured with mlr 6.24.0, `mlr -n put 'end{print 1 X 2}'`: U+1FAE9 gives `"\U0001fae9"`, U+105C0 `"\U000105c0"`, U+1C89 `"\u1c89"`, U+A7CB `"\ua7cb"` and U+10D40 `"\U00010d40"`; snip shows them as they are.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only characters newer than Unicode 15 in an error text show it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- One quoter in `Snip.Miller.Records.UnitLibrary` serves the four callers, and the four copies are gone.
- Unit tests pin the five measured characters above, and `LexerErrorDifferentialTests` compares them with the pinned mlr 6.24.0.
- The BL-727 line is gone from KnownDifferences.txt.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only characters newer than Unicode 15 in an error text show it.
