---
id: BL-184
title: Port Miller's XTAB reader and writer into Snip.Miller.Formats
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-180]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Xtab, Original/Miller/Snip.Miller.Formats.UnitTests/Xtab, Original/Miller/Snip.Miller.Formats.UnitLibrary/Abstractions/DisplayWidth.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Abstractions/DisplayWidthTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-184 — Port Miller's XTAB reader and writer into Snip.Miller.Formats

## Goal

Snip.Miller.Formats reads and writes XTAB byte for byte as mlr 6.24.0 does.

## Context

Split from BL-168. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027): its Go source at tag v6.24.0 (pkg/input, pkg/output) may be read and translated; the pinned mlr 6.24.0 binary (Get-UpstreamBinaries.ps1, mlr.exe) decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts; values and records come from Snip.Miller.Records (project reference). Bytes in and out through streams; no File access in units. Each format lives in its own subfolder of Snip.Miller.Formats.UnitLibrary and Snip.Miller.Formats.UnitTests so sibling tasks never touch the same file. Build on BL-180's seams. Cover XTAB's key padding, blank-line record separation, --ips/--ops for XTAB and --right alignment if 6.24.0 applies it to XTAB.

## Acceptance criteria

- [x] XTAB reads and writes the fixtures of its unit tests byte for byte as mlr 6.24.0 does, measured with the pinned binary.
- [x] XTAB's separator flags each have a unit test with mlr 6.24.0's measured output.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

- Ported from mlr 6.24.0's record_reader_xtab.go and record_writer_xtab.go; every expected output in Xtab/*Tests.cs and DisplayWidthTests.cs was measured with the pinned mlr.exe (`--ixtab --odkvp`, `--idkvp --oxtab`).
- Separator flags covered: --ifs, --ips, --ips-regex (reader); --ofs, --ops (one character pads, longer writes once), --ors (not used by XTAB) (writer); --xvright as XtabWriterOptions.RightAlignValues. Measured that --right does not reach XTAB, so it has no option here.
- Widened touches by Abstractions/DisplayWidth.cs and its test: mlr pads XTAB names by uniseg display width (CJK, emoji are two columns), and PPRINT/Markdown (BL-185) need the same measure, so it lives in Abstractions; no task in Doing names that file.
- Decisions in ADR-0112: empty --ips reads each line as a name with an empty value (mlr hangs); Devanagari conjunct width differs (GB9c) and is recorded there.
- Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary: 100% line, 100% branch, 0 failing members. Tests are string-only, so platform-neutral (CI criterion met by keeping them so).

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: bad251fc 758a1e3b 960668a0.
- 2026-12-17: Doing -> Done. Snip.Miller.Formats reads and writes XTAB byte for byte as mlr 6.24.0, with --ifs/--ips/--ips-regex/--ofs/--ops/--xvright and display-width padding
