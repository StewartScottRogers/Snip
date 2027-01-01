---
id: BL-1047
title: Close GF-0003: snip fuzzy does not know fzf's --threads, --bench, --ambidouble and --no-tty-default (on linux)
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Snip.Fzf.Options.UnitLibrary, Snip.Fzf.Options.UnitTests, Snip.Fzf.Filter.UnitLibrary, Snip.Fzf.Filter.UnitTests, Snip.Fzf.Render.UnitLibrary, Snip.Fzf.Render.UnitTests, Snip.Fzf.Terminal.UnitLibrary, Snip.Fzf.Terminal.UnitTests, Snip.Fzf.UnitLibrary, Snip.Fzf.UnitTests]
requirement: none
created: 2027-01-01
completed:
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

- [ ] A test per option shows `snip fuzzy` accepts it and that it does what fzf 0.76.0's manual says; each fails if the option does nothing.
- [ ] A missing or invalid value of `--threads` and `--bench` gives fzf 0.76.0's message and exit code, measured from the binary.
- [ ] `dotnet build -warnaserror` is clean and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) are green.
- [ ] `snip --ai-help` is kept right (CLAUDE.md).

## Notes

## Log

- 2027-01-01: Created.
- 2027-01-01: Backlog -> Doing. Criteria at claim: 674739d6 23bc9b16 1fd5de8c 7ef644b8.
- 2027-01-01: Doing -> Blocked. Stewart: approve one THIRD-PARTY-NOTICES.txt line (uniseg table now in Snip). Code is on subagent/BL-1047 (4e106cc0); its CI and Integration tests passed and the logs hold no failed test.
