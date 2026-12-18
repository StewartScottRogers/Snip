---
id: BL-235
title: Pin Miller's verb chain, .mlrrc and Options errors against mlr 6.24.0
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178, BL-233, BL-234]
touches: [Original/Miller/Snip.Miller.Options.UnitLibrary/MillerCommandLine.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerCommandLineParser.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerCommandLineOutcome.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerArgumentFile.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerRcLoader.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerShellWords.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerLines.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerOptionMessages.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerOptionSeams.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerOptions.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerVerbScan.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerVerbScanOutcome.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerVerbScanner.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerVerbSegment.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerFileRead.cs, Original/Miller/Snip.Miller.Options.UnitTests/MillerCommandLineParserTests.cs, Original/Miller/Snip.Miller.Options.UnitTests/MillerRcLoaderTests.cs, Original/Miller/Snip.Miller.Options.UnitTests/MillerShellWordsTests.cs, Original/Miller/Snip.Miller.Options.UnitTests/MillerSeamRecordTests.cs, Original/Miller/Snip.Miller.Options.UnitTests/FakeMillerSeams.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-235 — Pin Miller's verb chain, .mlrrc and Options errors against mlr 6.24.0

## Goal

Snip.Miller.Options splits the verb chain, reads .mlrrc and reports Options-level errors exactly as mlr 6.24.0 does.

## Context

Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 (pkg/cli, pkg/climain) may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts. Start from the parser, verb scanner and .mlrrc loader committed by BL-233. .mlrrc: MLRRC (__none__ reads none), else HOME/.mlrrc then ./.mlrrc, one flag per line, leading -- optional. Split the rest of the command line into verb segments on then, keeping each verb's arguments raw; file names follow the last verb. Errors are in Miller.md's Errors table: option "--x" not recognized, 'then' must have a verb after it; no arguments prints the usage on stderr.

## Acceptance criteria

- [ ] The verb chain is split on then into verb name and raw arguments plus trailing file names, and -n, --from, --mfrom, -s and --files are honoured, each pinned by a unit test.
- [ ] .mlrrc is read through injected seams as MLRRC, HOME and ./.mlrrc direct, each case unit tested.
- [ ] Each Options-level row of Miller.md's Errors table gives its exact message, pinned by a unit test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Options.UnitLibrary passes every gate.

## Notes

Split from BL-167.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: f4cec793 ee20ca55 78830d65 8bc57e7a.
