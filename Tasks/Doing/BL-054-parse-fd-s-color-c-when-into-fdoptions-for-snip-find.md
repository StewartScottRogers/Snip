---
id: BL-054
title: Parse fd's --color/-c <when> into FdOptions for snip find
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptionCatalogue.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptions.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/ColorValueParser.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/Snip.Fd.Options.UnitLibrary.csproj, Original/Fd/Snip.Fd.Options.UnitTests/ColorOptionParsingTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-054 — Parse fd's --color/-c <when> into FdOptions for snip find

## Goal

`FdCommandLineParser` accepts fd 10.5.2's `--color <when>` / `-c <when>` (`auto`, `always`, `never`) and sets `FdOptions.Color`, instead of answering "option '--color' is not yet ported from fd".

## Context

Filed by BL-045, which wires the colour into `snip find` and needs the parsed choice first. Today `--color` sits in `FdOptionCatalogue`'s unported list (line ~70), so the reader answers `FdUsageErrors.NotYetPorted`. Move it to the ported list like `--owner` / `--batch-size`, with a value parser (`ColorValueParser.cs`) giving `Snip.Output.ColorChoice` (CommandLine/Output, ADR-0021; add the project reference) and default `Auto`. Measure fd 10.5.2 (UpstreamVersions.json) for an invalid value (`fd --color sometimes`), a repeated `--color`, and `-c` before pinning the error text and exit code.

## Acceptance criteria

- [ ] `--color always|never|auto` and `-c <when>` parse to the matching `FdOptions.Color`; absent means `Auto`; pinned in `ColorOptionParsingTests.cs`.
- [ ] An invalid `--color` value prints fd 10.5.2's measured stderr bytes and exit code, pinned in a named test.
- [ ] `dotnet build` is clean and the fast tests are green; Measure-CodeQuality.ps1 passes for Snip.Fd.Options.UnitLibrary.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 8bfccf52 c5c078de 5d88817d.
