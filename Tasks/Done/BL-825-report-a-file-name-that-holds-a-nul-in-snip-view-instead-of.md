---
id: BL-825
title: Report a file name that holds a NUL in snip view instead of crashing
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests, Original/Bat/Snip.Bat.Options.UnitLibrary, Original/Bat/Snip.Bat.Options.UnitTests, Original/Bat/Snip.Bat.Decorations.UnitLibrary, Original/Bat/Snip.Bat.Decorations.UnitTests, Hosts/Api/Snip.Api.UnitTests/SnipClientTests.cs, Conformance/Bat/Snip.Conformance.Bat.IntegrationTests/BatDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Product/Upstreams/Bat.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-825 — Report a file name that holds a NUL in snip view instead of crashing

## Goal

snip view reports a file name that holds a NUL character as bat 0.27.0 does, and goes on with the next file.

## Context

Found by BL-647. A config file with a line that holds only a NUL gives a file of that name; an MCP or API call can give one too. Measured on 2026-12-23 (Linux x64): bat prints the other files, then `[bat error]: '<NUL>': file name contained an unexpected NUL byte`, exit 1. snip view ends with an unhandled ArgumentException from File.ReadAllBytes in `DiskBatFiles.Read` (exit 134).

## Acceptance criteria

- [x] A unit test pins the message, the exit code 1 and that the other files are printed.
- [x] Every other place snip view opens a FILE argument's path (size, Git changes) is checked with such a name.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

- `touches` was widened: the same crash was in `--file-name` (`BatPrinterFactory`), an empty FILE or `--file-name=` is refused by the option parser, a pager argument with a NUL was cut short, and a `.git` file can name a path with a NUL.
- Checked with 282 command lines against bat on Windows: 26 ended in an unhandled exception before, none after. What still differs is in `KnownDifferences.txt`, or is BL-954 (wildcards).
- FILE sizes and Git changes are read only after the file was read, so such a name does not reach them; both answer nothing for one all the same.
- Fixed on the spot: `--terminal-width=4<NUL>` was taken for 4, and Git changes were not found for a repository at the root of a drive.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 5c90aec2 d79881d9 8374a2f7.
- 2026-12-24: Doing -> Done. Such names are reported as bat 0.27.0 reports them; 282 command lines compared, none crashes.
