---
id: BL-627
title: Port Miller's GNU recutils format and remove the not-yet-ported answers for formats and verbs
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-422, BL-629, BL-620, BL-622, BL-623, BL-625, BL-626, BL-630, BL-631, BL-632, BL-633, BL-634, BL-635, BL-615, BL-616, BL-617, BL-619, BL-624]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Recutils, Original/Miller/Snip.Miller.Formats.UnitTests/Recutils, Original/Miller/Snip.Miller.Formats.UnitLibrary/FormatCatalogue, Original/Miller/Snip.Miller.Formats.UnitTests/FormatCatalogue, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRedirectRecordWriters.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/MillerJoinLeftFileFormat.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Miller/Snip.Miller.UnitTests/MillerRunTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerRedirectRecordWritersTests.cs, Original/Miller/Snip.Miller.UnitTests/VerbWiring/MillerJoinLeftFileFormatTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerRecutilsDifferentialTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerCommand.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/MillerVerbCatalogue.cs, Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.UnitTests/FakeMillerSystem.cs, Original/Miller/Snip.Miller.UnitTests/MillerHelpTests.cs, Original/Miller/Snip.Miller.UnitTests/VerbWiring/MillerVerbCatalogueTests.cs, Documentation/Product/Upstreams/Miller.md, Original/Miller/Snip.Miller.UnitLibrary/MillerHelpTopics.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerHelpSearch.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerUnportedOptions.cs, Original/Miller/Snip.Miller.UnitTests/MillerHelpSearchTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerUnportedOptionsTests.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary/IDslRecordWriters.cs, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests/DslRedirectSeamTests.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.Help.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-22
completed: 2026-12-27
---
# BL-627 — Port Miller's GNU recutils format and remove the not-yet-ported answers for formats and verbs

## Goal

`snip data` reads and writes recutils as mlr 6.24.0 does, and no format and no verb answers "not yet ported" any more.

## Context

See ADR-0233. This is the last format, so with it `FormatNotYetPortedException`, its handlers and its tests have nothing left to test: remove them here. BL-421 is then moot; if it is still in Backlog, move it to Deferred with that reason. Upstream: `pkg/input/record_reader_recutils.go` and `pkg/output/record_writer_recutils.go`.

Measured: a `%rec:` block is a record like any other (`"%rec": "Book"`); `+ y` continues a value on a new line; a backslash at a line's end joins the next line to it; a repeated name becomes `Author_2`, or an array with `--recutils-arrays`; a `# c` line after a blank line gives `mlr: recutils: missing ":" field separator in line "# c"`, exit 1, after the records before it. In output, maps are flattened, later lines start with `+ `, and `a b` is written as a name unchanged.

BL-628 was about the verbs and was merged into this task on 2026-12-24 (BL-928). See ADR-0233. After the family ports, `MillerVerbCatalogue.MillerVerbNames` and the ported verbs are the same 74 names, so the unported branch in `MillerRun.ScanVerb` and `MillerHelp.HelpVerbs`, and the test seam BL-629 added for it, can go. Main flags and help topics not yet ported are other tasks: leave theirs.

## Acceptance criteria

- [x] `--irecutils --ojson`, `--recutils`, `--recutils-arrays` and `--icsv --orecutils` match mlr 6.24.0 in `MillerRecutilsDifferentialTests` for every case in Context, CRLF input, empty input and a missing final newline.
- [x] Every format name mlr 6.24.0 accepts for `-i` and `-o` has a reader or writer, pinned by a unit test over both catalogues.
- [x] `FormatNotYetPortedException` is gone, and an unknown format name still gives mlr's own error.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary,Snip.Miller.UnitLibrary passes every gate.
- [x] A unit test pins that the ported verbs are exactly `mlr -l`'s 74 names.
- [x] `snip data help verb` followed by all 74 names prints mlr 6.24.0's text, compared in a run recorded under Notes, and `snip data nosuchverb` still gives mlr's own error, exit 1.
- [x] `Documentation/Product/Upstreams/Miller.md` and `Snip.Miller.UnitLibrary/CLAUDE.md` name each verb's library and no unported verb or format.

## Notes

- From BL-421: when the last format lands, `MillerRedirectRecordWriters.Create`'s catch of `FormatNotYetPortedException` goes, and so does what only it uses: `MillerDslException.ExitCode`'s setter, the exception documented on `IDslRecordWriters.Create`, and the not-yet-ported tests in `DslRedirectSeamTests` and `MillerRedirectRecordWritersTests`. Widen `touches` to the evaluator projects for that.
- Done: all of the above but `MillerDslException.ExitCode`'s setter, which stays: `DslCompiler` still sets exit 2 for mlr's panic.
- `touches` widened for the files that only the unported formats and verbs used: help topics and search, unported options, their tests, the DSL seam and two project CLAUDE.md files.
- The `MillerCommand(system, verbs)` test seam stays: cancellation, error and adapter tests use it to replace or add a verb. Only the unported-verb answers went.
- 2026-12-27, run: `help verb` with the 74 names of `mlr -l`, mlr 6.24.0 against the built `snip data` on Windows: both exit 0, stdout identical (77229 bytes), stderr empty. `nosuchverb`: both exit 1, identical stderr.
- BL-622's missing `--idcf` and `--odcf` in `MillerAiHelp` added with the recutils flags.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work more deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 100b1738 313aae3d 2bbf63f7 afa38396 71ea22d3 c6b670c6 84c746be.
- 2026-12-27: Doing -> Done. recutils ported; no format or verb answers not yet ported
