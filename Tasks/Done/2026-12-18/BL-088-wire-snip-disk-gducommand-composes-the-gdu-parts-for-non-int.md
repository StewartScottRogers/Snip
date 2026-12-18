---
id: BL-088
title: Wire snip disk: GduCommand composes the gdu parts for non-interactive mode
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-082, BL-083, BL-084, BL-085, BL-086, BL-087]
touches: [Original/Gdu/Snip.Gdu.UnitLibrary, Original/Gdu/Snip.Gdu.UnitTests, Documentation/Planning/Decisions/ADR-0132-gdu-command-wiring-and-the-options-it-does-not-port-yet.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-088 — Wire snip disk: GduCommand composes the gdu parts for non-interactive mode

## Goal

snip disk runs gdu 6.0.0's non-interactive mode end to end: it parses the options, scans, analyses and prints the listing or JSON, with gdu's exit codes.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md, BL-022), so its Go source at tag v6.0.0 may be read and translated; the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is gdu's non-interactive mode (Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md). Snip.Gdu.UnitLibrary is wiring only (its CLAUDE.md; Fd's FdCommand is the model). Compose Options (BL-082), Scanner and its filters (BL-083, BL-084), Analysis (BL-085) and Report (BL-086, BL-087); read the config file and home directory through the Options seams from the real environment at the edge. --version prints gdu's three version lines (Gdu.md), --help gdu's help text, help and completion as measured. The options for the terminal UI, web UI, database, archive browsing, --show-disks, --self-update and --enable-profiling answer through NotYetPorted.Report (exit 2) until ported; snip never touches the network, so record in an ADR how --web, --self-update and --enable-profiling behave.

## Acceptance criteria

- [x] snip disk -np on Gdu.md's fixture t prints what gdu 6.0.0 prints for each Listing row, with exit 0; every Errors row gives gdu's stderr line and exit 1.
- [x] --version, --help, help and completion print what the pinned binary prints.
- [x] GduCommand returns IsPorted true and an AiHelp listing the options snip disk takes and its exit codes, so snip --ai-help shows them; Snip.Gdu.UnitTests cover the wiring.
- [x] Follow-up tasks are filed for the terminal UI, the web UI, the database storage, archive browsing and --show-disks.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Gdu.UnitLibrary passes every gate.

## Notes

- 2026-12-18 (Claude sub-agent): `touches` widened from GduCommand.cs and the csproj to the whole
  Snip.Gdu.UnitLibrary (the wiring is split over files: GduCommandFinder, GduSubcommandRun,
  GduDiskRun, GduEnvironment, GduUnportedOptions, measured texts under Assets/) and the ADR; no
  task in Doing touches Original/Gdu.
- Measured on Windows with the pinned gdu 6.0.0 and compared byte for byte (scratch script, stdout,
  stderr and exit code) with `snip disk` on fixture t: every Listing and Errors row of Gdu.md, plus
  --version, --help, help [help|completion|completion bash], completion and each shell's script with
  and without --no-descriptions, the shell helps, cobra's flag errors, nested and duplicate roots,
  --output-attrs errors, export of a file root, file root with --since. Only differences: -A (not
  yet ported, on purpose) and -I with an invalid regex (RE2 text, BL-130).
- Decisions in ADR-0132. Follow-ups: BL-276 terminal UI, BL-277 web UI (Stewart: loopback socket),
  BL-278 database, BL-279 archive browsing, BL-280 --show-disks, BL-281 export cut by -s/-t/--depth,
  BL-282 -A and --exclusive-size, BL-283 __complete, BL-284 --enable-profiling/--self-update
  (Stewart), BL-285 --log-file and --write-config. BLOCK_SIZE is BL-133; the differential tests
  BL-089.
- Measure-CodeQuality.ps1 -Library Snip.Gdu.UnitLibrary: line 100%, branch 100%, 0 failing
  members, worst CRAP 10; Snip.Gdu.UnitTests 144 tests green.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 3dd94725 041bde96 85ce4e40 0e1e84a9 d700f6d5.
- 2026-12-18: Doing -> Done. snip disk runs gdu 6.0.0's non-interactive mode end to end (listing, filters, export, import, help, version, completion), matching every Gdu.md Listing and Errors row
