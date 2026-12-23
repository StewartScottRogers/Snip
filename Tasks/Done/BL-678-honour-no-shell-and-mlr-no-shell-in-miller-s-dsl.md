---
id: BL-678
title: Honour --no-shell and MLR_NO_SHELL in Miller's DSL
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-619]
touches: [Original/Miller/Snip.Miller.UnitLibrary/CommandRefusingProcesses.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/DslVerbScanner.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/JoinVerbAdapter.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/MillerJoinLeftFileFormat.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/MillerVerbAnswer.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/MillerVerbOutputs.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/OutputVerbAdapter.cs, Original/Miller/Snip.Miller.UnitTests/CommandRefusingProcessesTests.cs, Original/Miller/Snip.Miller.UnitTests/FakeMillerSystem.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerComparer.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerNoShellDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-678 — Honour --no-shell and MLR_NO_SHELL in Miller's DSL

## Goal

`snip data --no-shell put ...`, or `MLR_NO_SHELL` set, starts no program from the DSL, as mlr 6.24.0.

## Context

Found in BL-619. The flag is accepted and nothing in the DSL reads it: `snip data -n --no-shell put 'end{print system("echo hi")}'` runs the command and prints `hi`, where mlr prints `(error)`. A user who disables the shell for an untrusted program is not protected. `MillerVerbOutputs.StartCommand` already refuses for `tee -p`, with mlr's message; `MillerProcesses` is reached from `MillerDslSeams` for `system`, `exec` and the `|` redirects. Measured with the flag: `exec` prints `(error)`, `hostname()` still answers, and `print | "sort"` stops with `mlr: could not launch command "sort" for pipe-to: piped redirects are disabled by --no-shell / MLR_NO_SHELL`, exit 1. Best shared: one wrapper of `IMillerProcesses` that refuses, given to the DSL and to `tee -p` alike.

## Acceptance criteria

- [x] `system`, `exec` and `print | "cmd"` with `--no-shell`, and with `MLR_NO_SHELL=1`, start no program and match mlr's output and exit code in `MillerNoShellDifferentialTests`.
- [x] A unit test pins that no command reaches the fake processes for each of them.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.UnitLibrary passes every gate.

## Notes

- `touches` widened: the flag also counts among a verb's own flags, for the whole run and for the verbs before it (`tee -p x then put --no-shell ...` starts nothing), so every verb scan that takes main flags reports it to `MillerRun`. No other task in Doing names these files.
- One place refuses: `MillerRun` swaps `MillerSystem.Processes` for `CommandRefusingProcesses` after the command line is read and before any verb is built. `SideEffectGate` stays in `MillerProcesses`.
- Measured with mlr 6.24.0: only `1`, `true`, `True`, `TRUE`, `yes`, `Yes` and `YES` count in `MLR_NO_SHELL`; `0`, `no`, `on`, `tRUE` and empty do not. snip had refused `tee -p` for any value that was not empty. The variable is read once, before the program, so assigning or unsetting `ENV["MLR_NO_SHELL"]` changes nothing.
- The flag stands as a main flag, after `--` behind the chain, in `.mlrrc` (a profile's section only with that profile, none with `--norc`), in a `-s` file, and among the flags of `put`, `filter`, `tee`, `split` and `join`. As another flag's value it is only text.
- Starts no program, with or without the flag: `split`, `join --prepipe` (mlr ignores it) and `hostname()`. Not ported, so exit 2 and no program: `--prepipe`, `--prepipex`, `--prepipe-*`, `--gzin` and its kin, and `regtest`. With the flag mlr ends `--prepipe` and `regtest` with exit 1 and a message of its own; the port of `--prepipe` (BL-426 plans it) must start its command through `MillerSystem.Processes`. `.mlrrc` may not name a prepipe.
- Follow-ups: BL-691 (`ENV` outlives a run in the .NET API and MCP hosts), BL-692 (`-x`), BL-693 (closed pipe message).

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: d337f436 68571e26 d006a1c9.
- 2026-12-23: Doing -> Done. --no-shell and MLR_NO_SHELL start no program from the DSL or tee -p, compared with mlr 6.24.0.
