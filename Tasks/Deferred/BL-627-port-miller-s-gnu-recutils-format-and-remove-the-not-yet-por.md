---
id: BL-627
title: Port Miller's GNU recutils format and remove the not-yet-ported answer for formats
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-422, BL-629, BL-620, BL-622, BL-623, BL-625, BL-626]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Recutils, Original/Miller/Snip.Miller.Formats.UnitTests/Recutils, Original/Miller/Snip.Miller.Formats.UnitLibrary/FormatCatalogue, Original/Miller/Snip.Miller.Formats.UnitTests/FormatCatalogue, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRedirectRecordWriters.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/MillerJoinLeftFileFormat.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Miller/Snip.Miller.UnitTests/MillerRunTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerRedirectRecordWritersTests.cs, Original/Miller/Snip.Miller.UnitTests/VerbWiring/MillerJoinLeftFileFormatTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerRecutilsDifferentialTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-627 — Port Miller's GNU recutils format and remove the not-yet-ported answer for formats

## Goal

`snip data` reads and writes recutils as mlr 6.24.0 does, and no format answers "not yet ported" any more.

## Context

See ADR-0233. This is the last format, so with it `FormatNotYetPortedException`, its handlers and its tests have nothing left to test: remove them here. BL-421 is then moot; if it is still in Backlog, move it to Deferred with that reason. Upstream: `pkg/input/record_reader_recutils.go` and `pkg/output/record_writer_recutils.go`.

Measured: a `%rec:` block is a record like any other (`"%rec": "Book"`); `+ y` continues a value on a new line; a backslash at a line's end joins the next line to it; a repeated name becomes `Author_2`, or an array with `--recutils-arrays`; a `# c` line after a blank line gives `mlr: recutils: missing ":" field separator in line "# c"`, exit 1, after the records before it. In output, maps are flattened, later lines start with `+ `, and `a b` is written as a name unchanged.

## Acceptance criteria

- [ ] `--irecutils --ojson`, `--recutils`, `--recutils-arrays` and `--icsv --orecutils` match mlr 6.24.0 in `MillerRecutilsDifferentialTests` for every case in Context, CRLF input, empty input and a missing final newline.
- [ ] Every format name mlr 6.24.0 accepts for `-i` and `-o` has a reader or writer, pinned by a unit test over both catalogues.
- [ ] `FormatNotYetPortedException` is gone, and an unknown format name still gives mlr's own error.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary,Snip.Miller.UnitLibrary passes every gate.

## Notes

- From BL-421: when the last format lands, `MillerRedirectRecordWriters.Create`'s catch of `FormatNotYetPortedException` goes, and so does what only it uses: `MillerDslException.ExitCode`'s setter, the exception documented on `IDslRecordWriters.Create`, and the not-yet-ported tests in `DslRedirectSeamTests` and `MillerRedirectRecordWritersTests`. Widen `touches` to the evaluator projects for that.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
