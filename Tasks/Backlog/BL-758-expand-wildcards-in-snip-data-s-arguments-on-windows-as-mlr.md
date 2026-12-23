---
id: BL-758
title: Expand wildcards in snip data's arguments on Windows as mlr does outside MSYS2
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerCommand.cs, Original/Miller/Snip.Miller.UnitTests/MillerCommandTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerComparer.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/SeparatorRegexErrorDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-758 — Expand wildcards in snip data's arguments on Windows as mlr does outside MSYS2

## Goal

On Windows without `MSYSTEM` in the environment, `snip data` expands wildcards in its arguments to file names as mlr.exe 6.24.0 does.

## Context

Found in BL-672. Measured from PowerShell with no `MSYSTEM`: `mlr cat *.txt` reads the matching files, also when the argument is quoted, while `snip data cat *.txt` answers `mlr: open *.txt: The filename, directory name, or volume label syntax is incorrect.`. With `MSYSTEM=UCRT64` mlr does not expand either; `SHELL` and `TERM` change nothing. So `SeparatorRegexErrorDifferentialTests` (`--ifs-regex *`) passes when started from Git Bash and fails from plain PowerShell, where mlr takes a file name as the regex. The console host alone should expand: arguments of the .NET API and the MCP server are not a command line.

## Acceptance criteria

- [ ] Differential tests run `cat *.csv` and `--ifs-regex *` with and without `MSYSTEM`, and match mlr 6.24.0 on Windows whichever shell starts them.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the library changed.

## Notes

## Log

- 2026-12-23: Created.
