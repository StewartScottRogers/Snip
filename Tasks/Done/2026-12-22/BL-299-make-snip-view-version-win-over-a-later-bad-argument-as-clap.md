---
id: BL-299
title: Make snip view --version win over a later bad argument, as clap does in bat
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Bat/Snip.Bat.Options.UnitLibrary, Original/Bat/Snip.Bat.Options.UnitTests]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-299 — Make snip view --version win over a later bad argument, as clap does in bat

## Goal

bat --version --bogus prints bat's version and exits 0, and Snip.Bat.Options parses it the same way.

## Context

Measured in BL-111 with the pinned bat.exe: --version --bogus prints bat 0.27.0 (a1a7917) and exits 0, because clap's version action exits as soon as it is parsed; BatOptionsParser reports the unknown argument (exit 2). Measure which later errors --version and -V pre-empt (unknown argument, bad value, missing value) before changing BatCommandLineParser.

## Acceptance criteria

- [x] BatOptionsParser.Parse on --version --bogus gives options with Version set and no error, pinned by a unit test in Snip.Bat.Options.UnitTests, with each measured case.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Options.UnitLibrary passes every gate.

## Notes

Measured with the pinned bat.exe: `--version`/`-V` pre-empts every later error (unknown argument, bad, missing or unexpected value, repeat) and every conflict, and on the command line also a bad `BAT_OPTS`, config file or `BAT_*` value. Errors before it win, as does `--version=x`; `bat cache` has no `--version`; `--help` does not end the parse. The full fast-test run had one failure, the timed `Reset_HundredThousandItemsAndAChangedQuery_FinishesWithinFiveSeconds` (BL-518), which passed when rerun alone.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: ce9957a0 cc71697e.
- 2026-12-22: Doing -> Done. snip view --version wins over later errors, pinned by unit tests; quality gates pass.
