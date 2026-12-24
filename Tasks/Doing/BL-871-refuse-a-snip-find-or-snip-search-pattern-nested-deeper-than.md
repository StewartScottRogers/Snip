---
id: BL-871
title: Refuse a snip find or snip search pattern nested deeper than 250 as fd and ripgrep do
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Shared/RustRegex, Original/Fd/Snip.Fd.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Conformance/Fd, Conformance/Ripgrep]
requirement: none
created: 2026-12-24
completed:
---
# BL-871 — Refuse a snip find or snip search pattern nested deeper than 250 as fd and ripgrep do

## Goal

`snip find` and `snip search` answer a pattern whose groups or character classes nest more than 250 deep with their upstream's own error and exit code, and no pattern ends the process.

## Context

Found by BL-818 with probes under a memory and time limit. A pattern of one kind of deep nesting overflows the stack while the shared translator of the regex crate's syntax (`Shared/RustRegex`) or its caller reads it, and a stack overflow ends the process whatever catches exceptions. Since ADR-0353 it ends only that call's worker process in `snip-mcp`; `snip` at the command line, a program that uses the .NET API, and earlier `snip-mcp` builds end. Other deep patterns are accepted that the upstreams refuse, some after many seconds.

The regex crate's parser has a nest limit of 250. Measured on the pinned fd and ripgrep: 249 levels are accepted, 251 are refused with `exceed the maximum number of nested parentheses/brackets (250)`.

The exact input is not in this public repository on purpose. The generator of the pattern belongs in the test, at a depth just past the limit.

## Acceptance criteria

- [ ] Unit tests of `Snip.RustRegex` pin that groups, character classes and both together are accepted at the depth the pinned upstreams accept and refused one level deeper, and that a pattern of a million levels is refused without a stack overflow.
- [ ] Differential tests of `snip find` and `snip search` against the pinned fd and ripgrep, with a pattern on each side of the limit, match in exit code, standard output and standard error.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: a8024b29 eae0a53d 45a3a303.
