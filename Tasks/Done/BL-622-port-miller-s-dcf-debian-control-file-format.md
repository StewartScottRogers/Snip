---
id: BL-622
title: Port Miller's DCF (Debian control file) format
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-422, BL-620]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Dcf, Original/Miller/Snip.Miller.Formats.UnitTests/Dcf, Original/Miller/Snip.Miller.Formats.UnitLibrary/Flatten/AutoFlattenRule.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Flatten/AutoFlattenRuleTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerDcfDifferentialTests.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/CLAUDE.md, Documentation/Planning/Decisions/ADR-0526-snip-data-reads-and-writes-dcf-as-mlr-does-clearsigned-input-included.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-22
completed: 2026-12-27
---
# BL-622 — Port Miller's DCF (Debian control file) format

## Goal

`snip data` reads and writes DCF as mlr 6.24.0 does.

## Context

See ADR-0233. Upstream: `pkg/input/record_reader_dcf.go` and `pkg/output/record_writer_dcf.go`. Fill in the registrations in `Snip.Miller.Formats.UnitLibrary/Dcf`.

Measured:

- `Depends: b, c` is read as the array `["b", "c"]`. Measure which field names do that. An array is written back as `b, c`.
- A continuation line loses its leading space, ` .` is an empty line, and a value read over several lines ends in a newline. In output, later lines get one leading space.
- Records are not flattened for DCF output: a map is written as multi-line JSON with one space before each later line. So `AutoFlattenRule.Flattens` must say no for `dcf`; measure `--no-auto-flatten`, and unflattening too.
- A line without a colon gives `mlr: Bad line: 'nocolon` and, on the next line, `' has no ':'`, exit 1. A `#` line is a comment.

## Acceptance criteria

- [x] `--idcf --ojson`, `--dcf`, `--icsv --odcf` and `--ijson --odcf` match mlr 6.24.0 in `MillerDcfDifferentialTests` for every case in Context, an empty input, a missing final newline and CRLF line endings.
- [x] `AutoFlattenRuleTests` pins the measured answers for `dcf`.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

- ADR-0526. mlr also reads an OpenPGP clearsigned input (`.dsc`, `InRelease`) without its armour, which Context did not name; ported.
- Measured: the list fields are the 13 names in `DcfParagraph`; comment flags and separators are ignored; no type is inferred.
- `touches` widened for the project `CLAUDE.md` (format list) and the ADR.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work more deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: e6f17745 19423c9c 960668a0.
- 2026-12-27: Doing -> Done. snip data reads and writes DCF as mlr 6.24.0 does, clearsigned input included
