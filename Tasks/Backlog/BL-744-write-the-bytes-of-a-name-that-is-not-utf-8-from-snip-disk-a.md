---
id: BL-744
title: Write the bytes of a name that is not UTF-8 from snip disk as gdu does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-731]
touches: [Shared/StandardStreams, Original/Gdu/Snip.Gdu.UnitLibrary/GduLogFile.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GoQuote.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduNameDifferentialTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-744 — Write the bytes of a name that is not UTF-8 from snip disk as gdu does

## Goal

`snip disk` writes a name that is not UTF-8 to standard output, standard error and its log file with the bytes gdu 6.0.0 writes.

## Context

BL-731 (ADR-0297) holds such a byte as a lone surrogate, U+DC80 to U+DCFF (`PathBytes` in Snip.Gdu.Scanner), but the hosts' writers are UTF-8 `TextWriter`s that write U+FFFD for each. Measured on Linux: `gdu -np z` writes `62 61 64 FF` for the file `bad` + `FF`; snip writes `62 61 64 EF BF BD`. Go's slog quotes such a value and writes the byte as `\xff` (from Go's source; measure it). An export (`-o`) already matches, and must keep U+FFFD. Other commands write through the same shared writers: decide in an ADR how a port asks for bytes, and see BL-465 (snip fuzzy).

## Acceptance criteria

- [ ] The listing cases of `GduNameDifferentialTests` pass on Linux when they compare the bytes as they are.
- [ ] A unit test pins the bytes of a log line that names such a file, as measured from gdu.
- [ ] The line about these bytes in `KnownDifferences.txt` is gone or says only what is left.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
