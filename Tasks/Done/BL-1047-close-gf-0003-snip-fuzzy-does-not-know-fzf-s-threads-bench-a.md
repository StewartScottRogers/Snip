---
id: BL-1047
title: Close GF-0003: snip fuzzy does not know fzf's --threads, --bench, --ambidouble and --no-tty-default (on linux)
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Snip.Fzf.Options.UnitLibrary, Snip.Fzf.Options.UnitTests, Snip.Fzf.Filter.UnitLibrary, Snip.Fzf.Filter.UnitTests, Snip.Fzf.Render.UnitLibrary, Snip.Fzf.Render.UnitTests, Snip.Fzf.Terminal.UnitLibrary, Snip.Fzf.Terminal.UnitTests, Snip.Fzf.UnitLibrary, Snip.Fzf.UnitTests, Shared/TerminalDevices/Snip.TerminalDevices.UnitLibrary, Shared/TerminalDevices/Snip.TerminalDevices.UnitTests, Documentation/Planning/Decisions/ADR-0601-snip-fuzzy-s-threads-bench-ambidouble-and-tty-options.md, Documentation/Planning/Decisions/README.md, Documentation/Product/Upstreams/Fzf.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, THIRD-PARTY-NOTICES.txt]
requirement: none
created: 2027-01-01
completed: 2027-01-01
---
# BL-1047 — Close GF-0003: snip fuzzy does not know fzf's --threads, --bench, --ambidouble and --no-tty-default (on linux)

## Goal

`snip fuzzy` takes `--threads`, `--bench`, `--ambidouble` (with `--no-ambidouble`) and `--no-tty-default` as fzf 0.76.0 does.

## Context

- Finding GF-0003 (gap office, High). The task filer left this task's body empty; written by hand.
- Seen on linux: each answers `unknown option: <option>`, exit 2. Windows was not measured (BL-1045), so expect it there too.
- Yardstick: fzf 0.76.0's `man/man1/fzf.1` and `src/options.go`. `--threads=N` takes a positive integer; `--bench=DURATION`
  runs `--filter` repeatedly for that long and prints timings; `--ambidouble` counts ambiguous-width characters as two
  columns; `--no-tty-default` finds the TTY through standard error. Measure the real binary before pinning any output.

## Acceptance criteria

- [x] A test per option shows `snip fuzzy` accepts it and that it does what fzf 0.76.0's manual says; each fails if the option does nothing.
- [x] A missing or invalid value of `--threads` and `--bench` gives fzf 0.76.0's message and exit code, measured from the binary.
- [x] `dotnet build -warnaserror` is clean and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) are green.
- [x] `snip --ai-help` is kept right (CLAUDE.md).

## Notes

- Touches widened (no other task in Doing names these): `--tty-default`/`--no-tty-default` open the device in `Shared/TerminalDevices`; ADR-0601; the notice line for uniseg's table.
- `--tty-default=DEVICE` was refused too and is included.
- Windows, pinned fzf 0.76.0: 28 command lines of values and messages give the same output and exit code in both; `--bench` gives the same items, matches and share.
- Not compared: the `--ambidouble` screen and opening another tty (need Linux or macOS).
- Microsoft Defender quarantines `Snip.Csvkit.Sqlite.UnitLibrary` in Debug builds too (2027-01-01), so the solution does not build on this computer and `Test-Affected.ps1` exits 4. No Defender setting was touched.

- Project by project: 13 Fzf and TerminalDevices test projects and Bat's pass (Windows, fast tests); the six changed libraries pass the quality gates. Left: a clean solution build and the whole fast test run (criterion 3), in CI on the branch `subagent/BL-1047`, then integration. `snip --ai-help` was edited and read in source; `Snip.Console` could not be built to print it.

- Criterion 3 was met by CI on `subagent/BL-1047` (4e106cc0), not on this computer.

## Log

- 2027-01-01: Created.
- 2027-01-01: Backlog -> Doing. Criteria at claim: 674739d6 23bc9b16 1fd5de8c 7ef644b8.
- 2027-01-01: Doing -> Blocked. Stewart: approve one THIRD-PARTY-NOTICES.txt line (uniseg table now in Snip). Code is on subagent/BL-1047 (4e106cc0); its CI and Integration tests passed and the logs hold no failed test.
- 2027-01-01: Blocked -> Doing. Stewart approved the notices line on 2027-01-01, as relayed: 'yes, add the Snip notices line.' Criteria at claim: 674739d6 23bc9b16 1fd5de8c 7ef644b8.
- 2027-01-01: Doing -> Done. Merged into work/dark-factory (b0d300eb)
