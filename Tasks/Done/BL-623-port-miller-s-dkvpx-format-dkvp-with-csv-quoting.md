---
id: BL-623
title: Port Miller's DKVPX format (DKVP with CSV quoting)
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-422, BL-620]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Dkvpx, Original/Miller/Snip.Miller.Formats.UnitTests/Dkvpx, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerDkvpxDifferentialTests.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.Formats.UnitTests/FormatCatalogue, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-27
---
# BL-623 — Port Miller's DKVPX format (DKVP with CSV quoting)

## Goal

`snip data` reads and writes DKVPX as mlr 6.24.0 does.

## Context

See ADR-0233. Upstream: `pkg/input/record_reader_dkvpx.go` and `pkg/output/record_writer_dkvpx.go`. Fill in the registrations in `Snip.Miller.Formats.UnitLibrary/Dkvpx`. `--dkvpx`, `-i dkvpx` and `-o dkvpx` choose it; `--idkvpx` and `--odkvpx` are not flags in 6.24.0.

Measured: `"x,y"="a,b",z=3,"q""r"="1"` reads as three fields, `1` a number; a field without `=` takes its position as its name; a quoted name may hold a newline, and is written quoted again; an open quote runs to the end of the input without an error (`"open=1` gives field `1` with `open=1` and a newline).

## Acceptance criteria

- [x] `--dkvpx`, `-i dkvpx --ojson`, `--icsv -o dkvpx`, and `--ifs`, `--ips`, `--ofs` and `--ops` with it match mlr 6.24.0 in `MillerDkvpxDifferentialTests` for every case in Context, CRLF input and empty input.
- [x] Values holding the separators, a quote, a newline, a leading space and nothing are written as mlr quotes them.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

- 2026-12-27: Done. Ported from pkg/dkvpx at v6.24.0 (Miller is BSD 2-Clause). An empty line inside quotes adds no line feed, as in mlr. One difference noted in KnownDifferences.txt; no task filed.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work more deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: ce722d7c 0935f28f 960668a0.
- 2026-12-27: Doing -> Done. snip data reads and writes DKVPX as mlr 6.24.0 does
