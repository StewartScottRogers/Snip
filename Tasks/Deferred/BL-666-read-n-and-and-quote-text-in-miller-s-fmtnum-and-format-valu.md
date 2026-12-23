---
id: BL-666
title: Read %[n] and %* and quote text in Miller's fmtnum and format-values formats as Go's Sprintf does
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion/GoSprintf.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion/GoFormatDirective.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Conversion, Original/Miller/Snip.Miller.Verbs.Values.UnitLibrary/GoTextFormat.cs, Original/Miller/Snip.Miller.Verbs.Values.UnitTests/GoTextFormatTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerValuesVerbsDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-666 — Read %[n] and %* and quote text in Miller's fmtnum and format-values formats as Go's Sprintf does

## Goal

A `fmtnum`, `fmtifnum` or `format-values` format that formats text answers as mlr 6.24.0 does for an argument index, a `*` and the verbs `%T` and `%w`.

## Context

Found in BL-632. Measured with mlr 6.24.0, `fmtnum(17, ...)`: `%[1]s` gives `17`, `%[2]s` gives `%!s(BADINDEX)`, `%[1]5d` gives `%!d(BADINDEX)`, `%[1]x` gives `3137`, `%*d` gives `%!(BADWIDTH)%!d(MISSING)`, `%.*f` gives `%!(BADPREC)%!f(MISSING)`, `%T` gives `string` and `%#w` gives `%!w(string="17")`. snip's `GoSprintf.FormatString` reads none of these.

`format-values` has its own `GoTextFormat`, because no DSL function formats a string; it answers all of them but the argument indexes.

## Acceptance criteria

- [ ] Unit tests pin each measured answer in Context for `fmtnum`, and the argument indexes for `format-values`.
- [ ] A differential test compares the same formats with the pinned mlr 6.24.0.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
