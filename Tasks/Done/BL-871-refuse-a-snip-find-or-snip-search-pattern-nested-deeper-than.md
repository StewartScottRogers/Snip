---
id: BL-871
title: Refuse a snip find or snip search pattern nested deeper than 250 as fd and ripgrep do
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Shared/RustRegex, Original/Fd/Snip.Fd.UnitLibrary, Original/Fd/Snip.Fd.UnitTests, Original/Fd/Snip.Fd.Filters.UnitLibrary, Original/Fd/Snip.Fd.Filters.UnitTests, Conformance/Fd, Conformance/Ripgrep]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-871 — Refuse a snip find or snip search pattern nested deeper than 250 as fd and ripgrep do

## Goal

`snip find` and `snip search` answer a pattern whose groups or character classes nest more than 250 deep with their upstream's own error and exit code, and no pattern ends the process.

## Context

Found by BL-818 with probes under a memory and time limit. A pattern of one kind of deep nesting overflows the stack while the shared translator of the regex crate's syntax (`Shared/RustRegex`) or its caller reads it, and a stack overflow ends the process whatever catches exceptions. Since ADR-0353 it ends only that call's worker process in `snip-mcp`; `snip` at the command line, a program that uses the .NET API, and earlier `snip-mcp` builds end. Other deep patterns are accepted that the upstreams refuse, some after many seconds.

The regex crate's parser has a nest limit of 250. Measured on the pinned fd and ripgrep: 249 levels are accepted, 251 are refused with `exceed the maximum number of nested parentheses/brackets (250)`.

The exact input is not in this public repository on purpose. The generator of the pattern belongs in the test, at a depth just past the limit.

## Acceptance criteria

- [x] Unit tests of `Snip.RustRegex` pin that groups, character classes and both together are accepted at the depth the pinned upstreams accept and refused one level deeper, and that a pattern of a million levels is refused without a stack overflow.
- [x] Differential tests of `snip find` and `snip search` against the pinned fd and ripgrep, with a pattern on each side of the limit, match in exit code, standard output and standard error.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- `touches`: added fd's filters, where its patterns are built, and the tests of both fd libraries; no task in Doing names them. Left out Snip.Ripgrep.UnitLibrary, which needed no change.
- BL-485 (ADR-0352) had already done a part in this tree. This task gives `snip find` the whole limit, and names an error of syntax before depth (ADR-0373).
- The limit is 250 for fd and 249 for rg, whose `(?:)` around each pattern is a level.
- `snip search` still differs for unbalanced groups and patterns of several lines, because BL-506 holds its matcher: BL-872. `-P`: BL-873.
- .NET's own Regex handles patterns within the limit in well under a second, on both engines.

- Measured: Windows, Fd 141 passed, 0 failed, 3 skipped; Ripgrep 384 passed, 1 failed (`Log_OnSeveralThreads_HasTheSameLines`, BL-821), 4 skipped. Linux container, Fd 133, 0, 11; Ripgrep 385, 0, 4.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: a8024b29 eae0a53d 45a3a303.
- 2026-12-24: Doing -> Done. snip find refuses a pattern nested deeper than 250 as fd does, and names an error of syntax before depth; snip search keeps its limit of 249.
