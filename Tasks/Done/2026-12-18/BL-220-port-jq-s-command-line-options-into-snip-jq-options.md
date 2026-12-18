---
id: BL-220
title: Port jq's command-line options into Snip.Jq.Options
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-210]
touches: [Original/Jq/Snip.Jq.Options.UnitLibrary, Original/Jq/Snip.Jq.Options.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-220 — Port jq's command-line options into Snip.Jq.Options

## Goal

Snip.Jq.Options parses jq-1.8.2's command line exactly: every option in Jq.md, short-option bundling (-abcSjMr), -Ldir, --args and --jsonargs, the filter and file operands, and its usage errors.

## Context

Filed by BL-026. Usage errors are the message and the two lines `Use jq --help for help with command-line options,` and `or see the jq manpage, or online docs at https://jqlang.org`, exit 2 (Unknown option, --indent range -1..7, --arg takes two parameters, invalid JSON text passed to --argjson, -L takes a parameter). --help text is jq's verbatim. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081.

## Acceptance criteria

- [x] Every option in Jq.md parses, pinned by unit tests.
- [x] Every usage error Jq.md measures renders exactly, pinned by unit tests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Options.UnitLibrary passes every gate.

## Notes

- Translated main.c's option loop (jq-1.8.2, MIT) into JqCommandLineParser, with JqOptionTable (one line per option, in isoption order) and JqOptionHandlers; Options now references Snip.Jq.Json (ADR-0081) for --argjson/--jsonargs/--slurpfile values. --slurpfile/--rawfile are read during the loop through IJqArgumentFileReader, as jq does, so their errors interleave with usage errors in argument order.
- Measured with the pinned jq.exe on 2026-12-18: every usage error, -abcSjMr, -Ldir/-nL, --indent (+3, 07, -1 = tab, 0 = pretty unindented; " 3", "3x", 8, overflow rejected), --tab/-c/--indent interplay, first --arg wins, --argjson ignored for a known name, --slurpfile/--rawfile contents and errors, -h/-V/--build-configuration ending the loop, --run-tests. Help is pinned from the measured bytes (Measured/help-windows.txt); the Linux/macOS help (no -b line) and the four non-Windows --build-configuration strings were read from the jq-1.8.2 release binaries, which could not be run here.
- Known difference, recorded in the project CLAUDE.md: the Windows build treats a non-ASCII byte after "-" as an option letter (CRT locale isalpha); the port takes ASCII letters only. Left to the wiring (BL-221): default colour and program ".", realpath of -L, loading -f, text-mode translation.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 2fd8a532 b4a6b824 8c1db0cc.
- 2026-12-18: Doing -> Done. Snip.Jq.Options parses jq-1.8.2's whole command line and renders its usage errors, help and version texts exactly
