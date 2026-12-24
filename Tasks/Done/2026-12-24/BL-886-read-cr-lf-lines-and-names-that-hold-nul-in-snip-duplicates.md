---
id: BL-886
title: Read CR LF lines and names that hold NUL in snip duplicates without losing files or crashing
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Duff/Snip.Duff.UnitLibrary, Original/Duff/Snip.Duff.UnitTests, Conformance/Duff, Hosts/Api/Snip.Api.UnitTests/SnipClientNulInArgumentTests.cs, Documentation/Planning/Decisions/ADR-0382-snip-duplicates-drops-one-cr-before-lf-from-names-on-windows.md, Documentation/Planning/Decisions/README.md, Documentation/Product/Upstreams/Duff.md]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-886 — Read CR LF lines and names that hold NUL in snip duplicates without losing files or crashing

## Goal

On Windows, `snip find | snip duplicates` finds the duplicates in Windows PowerShell 5.1, and a name that holds NUL is reported in duff's form instead of ending `snip` with a stack trace.

## Context

Reported by Snippy for 0.1.0-preview.2 and seen again on Windows at 7997badd:

- Names on standard input that end in CR LF keep the CR. Each is then reported as `duff: shop\a.csv: The filename, directory name, or volume label syntax is incorrect. : '<full path>'` with exit 0, and no duplicate is found. Windows PowerShell 5.1 ends every line it pipes to a program with CR LF. The same names with LF work. duff has no Windows build, so nothing upstream decides this; Snippy asks that the CR is dropped on Windows. A CR can be part of a name on Linux and macOS and must stay there.
- `snip find -0 -t f . shop | snip duplicates` (without `-0` on the right) ends in `System.ArgumentException: Null character in path` from `DiskDuffFileSystem.ReadWindowsStatus`, exit 127. duff is written in C, where a name read with NUL in it ends at the NUL: read from its source how it would answer.

## Acceptance criteria

- [x] Unit tests: on Windows a name line loses one CR before its LF, and at the end of the input; with `-0` and on other systems nothing is dropped.
- [x] A test pipes names through Windows PowerShell 5.1 into `snip duplicates` and finds the cluster.
- [x] A name that holds NUL, on standard input and as an argument through the .NET API, gives duff's answer and exit code on every platform, in unit tests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for Snip.Duff.UnitLibrary.

## Notes

- Decisions: ADR-0382. `touches` widened by the API test, the ADR and the upstream page; no other task in `Doing` names them.
- The exit code 0 when every name fails is duff's own (`main` ends in `exit(EXIT_SUCCESS)`), so it stays.
- Also fixed: a name of only spaces ended in a stack trace on Windows; it is now `No such file or directory`.
- What else reads names, measured on Windows with CR LF lines against the pinned upstreams:
  - `snip list --stdin`: loses every name and exits 2, byte for byte as eza does. BL-887 needs no change for CR LF.
  - `snip data --files`: loses every name and exits 1, byte for byte as Miller does.
  - `snip search --in` and `-f`, and `snip fuzzy`: drop the CR and find the names, as rg and fzf do.
  - `snip disk -X`: the same output as gdu. Its lines are patterns, not files to read.
  - `snip find`, `snip view` and `snip csv` read no list of names. bat has no `--file-list`, and `snip view` refuses it as bat does.
- Tests: the 37 duff differential tests, seven of them new, match duff 0.5.2 in the Linux container; six tests go through Windows PowerShell 5.1. PowerShell 7.7, cmd.exe and the MCP server were tried by hand and find the cluster too.
- Filed: BL-904 (`a` and `a.` are taken for one file on Windows) and BL-905 (`snip search --in` drops a byte order mark, rg keeps it).

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: dcd0f67d 3cc6fc7a 67f4c6b6 ff8c0f68.
- 2026-12-24: Doing -> Done. snip duplicates finds the files named in CR LF lines on Windows, and a name that holds NUL ends there as in duff
