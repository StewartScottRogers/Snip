---
id: BL-919
title: Give snip search --pre a file name that cmd.exe cannot run and find its programs as rg does
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests, Original/Ripgrep/Snip.Ripgrep.Searcher.IntegrationTests, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/RipgrepHostname.cs, Conformance/Ripgrep]
requirement: none
created: 2026-12-24
completed:
---
# BL-919 — Give snip search --pre a file name that cmd.exe cannot run and find its programs as rg does

## Goal

A file name never becomes part of a command that `cmd.exe` runs when `snip search --pre` starts a batch file, and the programs `snip search` starts are found where rg 16.0.0 finds them.

## Context

Found in BL-716 and measured on Windows on 2026-12-24 with a batch file of our own given to `--pre`. For a file named `d&ver&e.txt`, rg gives it `".\d&ver&e.txt"`; snip gives it `.\d` and `cmd.exe` then runs `ver` and `e.txt`. For `c%OS%.txt`, rg gives `".\c%OS%.txt"` and snip `.\cWindows_NT.txt`. So a file in a folder that a person only searches can run a command. `SystemChildProcessStarter` gives the arguments to .NET, which quotes for ordinary programs and not for `cmd.exe`.

`Shared/ProgramStart` (ADR-0380) has what fd and bat use for this: `RustBatchFileCommandLine`, `SearchPath`, `ProgramStartName`. Read but not measured: off Windows `ExecutableResolver` gives a bare name back and `Process.Start` then looks beside snip and in the current directory before `PATH`, for `--pre`, for `--hostname-bin` and for the decompression programs of `-z`; and a quoted entry of `PATH` with a `;` in it is split. Remove the variable `NoDefaultCurrentDirectoryInExePath` when measuring: it hides the search of the current directory on Windows.

## Acceptance criteria

- [ ] For a batch file given to `--pre`, a file name with `&`, `%`, `^` or a quotation mark reaches it as it does from rg, shown by a differential test on Windows.
- [ ] Notes record which program rg and snip each run for `--pre`, `--hostname-bin` and `-z` on Linux when the current directory holds one of the name.
- [ ] Each difference found is fixed with a unit test, or has a task of its own.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 87947850 2c6954d0 88c79b79.
- 2026-12-24: Doing -> Backlog. The computer is rebooted: nothing was written yet, so it starts afresh in the next shift
- 2026-12-24: Backlog -> Doing. Criteria at claim: 87947850 2c6954d0 88c79b79.
