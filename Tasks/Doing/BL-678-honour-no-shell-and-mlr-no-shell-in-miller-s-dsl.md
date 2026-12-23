---
id: BL-678
title: Honour --no-shell and MLR_NO_SHELL in Miller's DSL
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-619]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerDslSeams.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/MillerVerbOutputs.cs, Original/Miller/Snip.Miller.UnitTests/MillerCommandTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerNoShellDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-678 — Honour --no-shell and MLR_NO_SHELL in Miller's DSL

## Goal

`snip data --no-shell put ...`, or `MLR_NO_SHELL` set, starts no program from the DSL, as mlr 6.24.0.

## Context

Found in BL-619. The flag is accepted and nothing in the DSL reads it: `snip data -n --no-shell put 'end{print system("echo hi")}'` runs the command and prints `hi`, where mlr prints `(error)`. A user who disables the shell for an untrusted program is not protected. `MillerVerbOutputs.StartCommand` already refuses for `tee -p`, with mlr's message; `MillerProcesses` is reached from `MillerDslSeams` for `system`, `exec` and the `|` redirects. Measured with the flag: `exec` prints `(error)`, `hostname()` still answers, and `print | "sort"` stops with `mlr: could not launch command "sort" for pipe-to: piped redirects are disabled by --no-shell / MLR_NO_SHELL`, exit 1. Best shared: one wrapper of `IMillerProcesses` that refuses, given to the DSL and to `tee -p` alike.

## Acceptance criteria

- [ ] `system`, `exec` and `print | "cmd"` with `--no-shell`, and with `MLR_NO_SHELL=1`, start no program and match mlr's output and exit code in `MillerNoShellDifferentialTests`.
- [ ] A unit test pins that no command reaches the fake processes for each of them.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: d337f436 68571e26 d006a1c9.
