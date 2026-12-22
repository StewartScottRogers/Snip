---
id: BL-176
title: Wire snip data: MillerCommand composes the Miller parts
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178, BL-233, BL-234, BL-235, BL-180, BL-181, BL-182, BL-183, BL-184, BL-185, BL-186, BL-187, BL-169, BL-170, BL-171, BL-172, BL-173, BL-188, BL-189, BL-190, BL-191, BL-192, BL-193, BL-194, BL-195, BL-196, BL-197, BL-198, BL-199, BL-200, BL-201, BL-175]
touches: [Original/Miller/Snip.Miller.UnitLibrary, Original/Miller/Snip.Miller.UnitTests, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerMainFlags.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerMainFlagParse.cs, Original/Miller/Snip.Miller.Options.UnitTests/MillerMainFlagsTests.cs, Documentation/Planning/Decisions/ADR-0168-snip-data-answers-not-yet-ported-for-millers-unported-verbs-formats-and-flags.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-176 — Wire snip data: MillerCommand composes the Miller parts

## Goal

snip data runs mlr 6.24.0's command line end to end: main flags, a then-chain of the ported verbs, files or standard input, Miller's output bytes and exit codes 0 and 1.

## Context

Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts. MillerCommand.Run replaces NotYetPorted.Report: Snip.Miller.Options parses, Snip.Miller.Formats reads each file (or standard input; -n reads none) and writes the output, the verbs of the four Verbs libraries and put and filter from Snip.Miller.Dsl.Evaluator run in chain order, and end of stream flows down the chain. Errors print mlr: ... on stderr and return 1 (Miller.md, Exit codes). --help, --version, -l and help verb <name> print Miller's text (measure it). Supply the seams: environment lookup (MLRRC, HOME, TZ, the MLR_* colour variables), file reader, join's left-file record source, redirect writers; file-open errors carry the platform's OS text (Windows: The system cannot find the file specified.). For one of Miller's 74 verbs not yet ported, measure nothing to copy: decide what snip data prints (NotYetPorted-style, exit 2, or Miller's unknown-verb message) and record it in an ADR. Keep snip --ai-help right for snip data: find where it is written with Grep before editing and add that file to touches. When done, file with the board script a docs task to plan Miller's other 48 verbs and the YAML, DCF, recutils, USV/ASV, box and gen formats into part libraries.

## Acceptance criteria

- [x] snip data --icsv --ojson cat in.csv, --icsv --opprint head -n 1 then put '$c=$a+$b' in.csv, and each other Runs row of Miller.md give mlr 6.24.0's stdout, stderr and exit code, pinned by unit tests on in-memory files.
- [x] Each row of Miller.md's Errors table that the ported verbs reach gives Miller's message and exit 1, pinned by a unit test.
- [x] snip --ai-help describes snip data and its main flags as they now work.
- [x] The task planning Miller's remaining verbs and formats exists in Backlog.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.UnitLibrary passes every gate.

## Notes

- Touches widened (no Doing task touched Miller): Snip.Miller.Options gains a public MillerMainFlags.Parse over its internal flag table, which put/filter, join's left file and the redirect writers need; ADR-0168 and its README row.
- Measured about 150 command lines against mlr 6.24.0 byte for byte (exit, stdout, stderr). 143 match, and every remaining difference has its own task: unported verbs and formats (BL-422), --seed (BL-423), Windows time zones (BL-424), help flags and topics (BL-425), unported main flags (BL-426), --ifs-regex with CSV (BL-419), the CSV comment prefix (BL-420), and redirects to unported formats (BL-421).
- Found while measuring and fixed here: system() and pipes use mlr's shell (sh inside MSYS2, else %COMSPEC%); redirects to stdout are written ahead of held records; --tz sets TZ in the environment; join -i checks the format name.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 22b0d36e 383793ba ac45ef13 8f80e66d d006a1c9.
- 2026-12-18: Doing -> Done. snip data runs mlr 6.24.0's command line end to end over the 27 ported verbs; 143 of about 150 measured command lines match byte for byte, and BL-422 to BL-421 cover the rest
