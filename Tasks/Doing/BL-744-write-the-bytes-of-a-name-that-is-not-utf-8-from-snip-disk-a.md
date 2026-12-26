---
id: BL-744
title: Write the bytes of a name that is not UTF-8 from snip disk and snip find as gdu and fd do
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-731]
touches: [Shared/StandardStreams, Original/Gdu/Snip.Gdu.UnitLibrary/GduLogFile.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GoQuote.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduNameDifferentialTests.cs, Original/Fd/Snip.Fd.Output.UnitLibrary, Original/Fd/Snip.Fd.Output.UnitTests, Original/Fd/Snip.Fd.UnitLibrary, Original/Fd/Snip.Fd.UnitTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed:
---
# BL-744 — Write the bytes of a name that is not UTF-8 from snip disk and snip find as gdu and fd do

## Goal

On Linux and macOS `snip disk` writes a name that is not UTF-8 to standard output, standard error and its log file, and `snip find` to standard output, with the bytes gdu 6.0.0 and fd 10.5.2 write. `snip find` colours and judges such an entry as fd does.

## Context

BL-731 (ADR-0297) holds such a byte as a lone surrogate, U+DC80 to U+DCFF (`PathBytes` in Snip.Gdu.Scanner), but the hosts' writers are UTF-8 `TextWriter`s that write U+FFFD for each. Measured on Linux: `gdu -np z` writes `62 61 64 FF` for the file `bad` + `FF`; snip writes `62 61 64 EF BF BD`. Go's slog quotes such a value and writes the byte as `\xff` (from Go's source; measure it). An export (`-o`) already matches, and must keep U+FFFD. Other commands write through the same shared writers: decide in an ADR how a port asks for bytes, and see BL-465 (snip fuzzy).

BL-788 asked the same for `snip find` and was merged into this task on 2026-12-24 (BL-928). Measured on fd 10.5.2 for Linux with names holding the byte FF (ADR-0324):
- to a pipe without colour fd writes the byte FF; snip writes U+FFFD, so `snip find -0 | xargs -0` cannot open the file;
- with `--color always` both write U+FFFD, but fd colours a link of such a name as a link and snip leaves it plain;
- `-t x` lists such a file in snip although it is not executable; fd does not list it.
If `Snip.Walk` must change, file that as its own task first.

## Acceptance criteria

- [ ] The listing cases of `GduNameDifferentialTests` pass on Linux when they compare the bytes as they are.
- [ ] A unit test pins the bytes of a log line that names such a file, as measured from gdu.
- [ ] The line about these bytes in `KnownDifferences.txt` is gone or says only what is left.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.
- [ ] Unit tests, run on Linux, pin the three cases of `snip find` to fd 10.5.2's bytes.

## Notes

ADR-0415 (BL-732): at a terminal `snip disk` writes a byte 80 to 9F that is not UTF-8 as `\x9b`, because a terminal that is not in UTF-8 takes it for a C1 control. `snip find` writes what fd writes there: measure it. To a pipe or a file both write the byte.

Since BL-940 `ControlCharacterText` does this for the listing, `-d` and messages of `snip disk`. `GduTuiRun.WithoutControls`, for the lines printed after the terminal UI closes, does not know such bytes yet: it has to replace them too once they are written as bytes.

## Log

- 2026-12-23: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: c5d83d9d 5a14146b 71acf67e 45a3a303 471f81fd.
- 2026-12-26: Doing -> Backlog. Stopped just after the claim because the session restarts. No work was done.
- 2026-12-26: Backlog -> Doing. Criteria at claim: c5d83d9d 5a14146b 71acf67e 45a3a303 471f81fd.
