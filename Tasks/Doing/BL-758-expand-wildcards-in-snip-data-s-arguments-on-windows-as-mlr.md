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

- Measured in BL-587 with mlr 6.24.0, arguments passed exactly and no shell. An empty `MSYSTEM` counts as unset; the rest is with it unset:
  - Every argument is expanded, not only file names: `--ifs-regex *` and `--ifs *` take the first match as the value and the second as the verb; `put *` with `-dash.log` as the first match exits 1 with `mlr put: option not recognized`. `--ifs-regex ?` with one matching file `x` exits 0 with `x` as the regex, and `a**` matches `a.csv`.
  - `*`, `?`, `*.csv`, `[ab]*` and `with s*` expand; `"*.csv"` on the raw command line does too. `sub/*.csv` and `sub\*.csv` both give `sub\c.csv`, with a backslash.
  - A pattern matching nothing, or any pattern in an empty directory, stays as written. So does a malformed one (`[a`).
  - A match with a space stays one argument. A match with a leading dash (`-dash.log`) is then read as an option: `mlr: option "-dash.log" not recognized. Please run "mlr --help" for usage information.`, exit 1.
  - An argument holding single quotes, `'*'` or `'*.csv'`, loses them and is then expanded. One holding double quotes, `"*"`, is unchanged.
  - The source is `GetArgs` in `pkg/platform/getargs_windows.go` at v6.24.0. It also joins arguments from one that starts with `'` to one that ends with `'`; that joining was read, not measured.
- `SeparatorRegexErrorDifferentialTests` now sets `MSYSTEM` through `MillerComparer.AssertMatchesInEnvironmentAsync` and needs no change here. Cases with it unset need `MSYSTEM` removed, not only left out: a run from Git Bash inherits it.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 93ace4bb c24c0524.
