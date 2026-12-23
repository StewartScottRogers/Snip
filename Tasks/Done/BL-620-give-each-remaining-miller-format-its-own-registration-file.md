---
id: BL-620
title: Give each remaining Miller format its own registration file and port the gen input format
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-422]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/FormatCatalogue, Original/Miller/Snip.Miller.Formats.UnitTests/FormatCatalogue, Original/Miller/Snip.Miller.Formats.UnitLibrary/Gen, Original/Miller/Snip.Miller.Formats.UnitTests/Gen, Original/Miller/Snip.Miller.Formats.UnitLibrary/Dcf, Original/Miller/Snip.Miller.Formats.UnitLibrary/Dkvpx, Original/Miller/Snip.Miller.Formats.UnitLibrary/Recutils, Original/Miller/Snip.Miller.Formats.UnitLibrary/Yaml, Original/Miller/Snip.Miller.UnitLibrary/MillerFormatSettings.cs, Original/Miller/Snip.Miller.UnitTests/MillerFormatSettingsTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRecordStream.cs, Original/Miller/Snip.Miller.UnitTests/MillerRecordStreamTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerRunTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerRedirectRecordWritersTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerGenDifferentialTests.cs, Original/Miller/Snip.Miller.Formats.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.Records.UnitLibrary/IInputLimitingTransformer.cs, Original/Miller/Snip.Miller.Verbs.Basic.UnitLibrary/HeadTransformer.cs, Original/Miller/Snip.Miller.Verbs.Basic.UnitTests/HeadVerbTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerChain.cs, Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-620 — Give each remaining Miller format its own registration file and port the gen input format

## Goal

`snip data --igen` generates records as mlr 6.24.0 does, and porting any other format changes only that format's folder.

## Context

See ADR-0233, "Formats". `RecordReaderCatalogue` and `RecordWriterCatalogue` name every format in shared tables, and list `dkvpx`, `yaml`, `dcf`, `recutils` and `gen` as unported. Give each of these five a folder with a reader registration and a writer registration (gen has no writer): the name, and how to make it, or nothing while it is not ported. The catalogues read the registrations, so the unported lists come from them.

Add the options the ports will need to `InputFormatSettings` and `OutputFormatSettings`, and fill them in `MillerFormatSettings`: gen's four values, `--recutils-arrays` and `--yarray` (`MillerReaderOptions` and `MillerWriterOptions` already hold them).

`MillerAiHelp` still lists gen as unported until BL-629 makes its lists from the catalogues; leave that file to it.

The tests that use `yaml` as the unported example (`MillerRunTests`, `MillerRedirectRecordWritersTests`, both catalogue tests) move to `recutils`, which BL-627 ports last.

Measured gen: it opens no input file and reads no standard input (`--igen --gen-stop 2 cat nosuch.csv` works); `FILENAME` is `(gen-pseudo-reader)`; `-n --igen` still generates; `--gen-stop` alone chooses it; steps may be negative or fractional; `--gen-start x` gives `mlr: gen: start "x" is not parseable as number`, exit 1. With `--gen-step 0`, `head -n 2` ended: a step of 0 never ends by itself, so the stream must not wait for the generator to finish. Measure how mlr stops it.

## Acceptance criteria

- [x] `--igen` with each `--gen-*` flag, each measured case in Context, a missing file name and `-n` match mlr 6.24.0 in `MillerGenDifferentialTests`.
- [x] `--igen --gen-step 0 --gen-stop 3 head -n 2` ends with mlr's output.
- [x] `dcf`, `dkvpx`, `recutils` and `yaml` still answer not yet ported, exit 2, as input and output, pinned by unit tests that take the names from the catalogues.
- [x] Neither catalogue class names any of the five formats outside its list of registrations.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary,Snip.Miller.UnitLibrary passes every gate.

## Notes

- `touches` widened: `head` must tell the stream it wants no more, or a step of 0 never ends. `IInputLimitingTransformer` (new, in Records) carries that from `HeadTransformer` through `MillerChain`. The two libraries' `CLAUDE.md` say how gen and the registrations work. No task in Doing names any of these files.
- How mlr stops gen (`pseudo_reader_gen.go`): after each full batch it looks for the signal ungrouped `head` sends on the first record past its count. Any verb after or before `head` passes it on, except `tee`. `NR` in an `end` block after a stopped generator depends on mlr's timing (1,500 or 2,000 measured); Snip stops after the first full batch. For BL-619: `tee` before `head` must not be cut short.
- Only generated input stops early. mlr read files of up to 5,000 records whole, so files are still read to their end: BL-638.
- `join` with a gen left side still opens its left file, in `VerbWiring`, which BL-629 holds: BL-637.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: c78b6592 430046d4 0330aba0 9143cef8 afa38396.
- 2026-12-23: Doing -> Done. gen input matches mlr 6.24.0 in 27 differential cases; dcf, dkvpx, recutils and yaml register from their own folders; every quality gate passes. BL-637 and BL-638 hold the follow-ups.
