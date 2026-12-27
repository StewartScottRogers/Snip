---
id: BL-973
title: Pass the output of a snip find -x or -X command on byte for byte
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fd/Snip.Fd.UnitLibrary/TextWriterByteStream.cs, Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Fd/Snip.Fd.UnitTests, Shared/StandardStreams, Conformance/Fd/Snip.Conformance.Fd.IntegrationTests]
requirement: none
created: 2026-12-26
completed: 2026-12-26
---
# BL-973 — Pass the output of a snip find -x or -X command on byte for byte

## Goal

What a program run by `snip find -x` or `-X` writes reaches the standard output and error of the `snip` executable byte for byte, as it does under fd.

## Context

`ProcessCommandLauncher` writes each command's output to `TextWriterByteStream` (`Snip.Fd`), which decodes it as UTF-8 onto the host's writer (ADR-0025), so every byte that is not UTF-8 becomes U+FFFD. fd's commands inherit its streams. Seen on Linux in BL-968 with a `printf` of a name that is not UTF-8; `-x cat` of any binary file takes the same path, so `snip find -e gz -x zcat {} > out` writes a broken file. The .NET API and the MCP server take only text and keep the decoding.

## Acceptance criteria

- [x] Differential tests against fd compare the bytes of `-x` and `-X` output that is not UTF-8, on standard output and standard error.
- [x] A caller's own writer (the .NET API, the MCP server) still gets valid text.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.
## Notes

ADR-0474. Widened nothing. Differential tests: FdExecOutputBytesDifferentialTests passed against fd 10.5.2 on Windows and, in the upstream test container, on Linux. A command still sees pipes, not a terminal: filed as BL-977.

## Log

- 2026-12-26: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: adac33e4 eaae36f2 45a3a303.
- 2026-12-26: Doing -> Done. -x and -X output reaches the process's own streams byte for byte (ADR-0474)
