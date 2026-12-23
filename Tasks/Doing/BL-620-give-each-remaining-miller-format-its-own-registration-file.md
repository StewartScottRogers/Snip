---
id: BL-620
title: Give each remaining Miller format its own registration file and port the gen input format
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-422]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/FormatCatalogue, Original/Miller/Snip.Miller.Formats.UnitTests/FormatCatalogue, Original/Miller/Snip.Miller.Formats.UnitLibrary/Gen, Original/Miller/Snip.Miller.Formats.UnitTests/Gen, Original/Miller/Snip.Miller.Formats.UnitLibrary/Dcf, Original/Miller/Snip.Miller.Formats.UnitLibrary/Dkvpx, Original/Miller/Snip.Miller.Formats.UnitLibrary/Recutils, Original/Miller/Snip.Miller.Formats.UnitLibrary/Yaml, Original/Miller/Snip.Miller.UnitLibrary/MillerFormatSettings.cs, Original/Miller/Snip.Miller.UnitTests/MillerFormatSettingsTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRecordStream.cs, Original/Miller/Snip.Miller.UnitTests/MillerRecordStreamTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerRunTests.cs, Original/Miller/Snip.Miller.UnitTests/MillerRedirectRecordWritersTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerGenDifferentialTests.cs]
requirement: none
created: 2026-12-22
completed:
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

- [ ] `--igen` with each `--gen-*` flag, each measured case in Context, a missing file name and `-n` match mlr 6.24.0 in `MillerGenDifferentialTests`.
- [ ] `--igen --gen-step 0 --gen-stop 3 head -n 2` ends with mlr's output.
- [ ] `dcf`, `dkvpx`, `recutils` and `yaml` still answer not yet ported, exit 2, as input and output, pinned by unit tests that take the names from the catalogues.
- [ ] Neither catalogue class names any of the five formats outside its list of registrations.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary,Snip.Miller.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: c78b6592 430046d4 0330aba0 9143cef8 afa38396.
