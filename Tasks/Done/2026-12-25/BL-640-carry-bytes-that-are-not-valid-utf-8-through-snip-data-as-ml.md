---
id: BL-640
title: Carry bytes that are not valid UTF-8 through snip data as mlr does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-621]
touches: [Original/Miller, Conformance/Miller, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-640 — Carry bytes that are not valid UTF-8 through snip data as mlr does

## Goal

`snip data` reads and writes a byte that is not valid UTF-8 as the same byte, as mlr 6.24.0 does.

## Context

Found in BL-621. Input is decoded as UTF-8 with U+FFFD for each bad byte (ADR-0141, `MillerDiskFiles`), so the byte is lost. Measured with mlr 6.24.0: `a=<FF>` read with `--idkvp --ojson cat` writes `FF` inside the JSON string, `--icsv --odkvp --ofs <backslash>xff` writes `FF` between fields, and `--idkvp --ifs <backslash>xff` splits at `FF`. snip writes `EF BF BD` for the first two and does not split in the third. ADR-0242 already holds such a separator byte as a lone surrogate (U+DC80 to U+DCFF); an encoding that does the same for input and turns it back into the byte on output would close all three. Standard input and output belong to `Snip.Console`, which every command shares, so the other commands must keep their bytes.

## Acceptance criteria

- [x] The three cases in Context, from standard input and from a file, match mlr 6.24.0 byte for byte in a new differential test class.
- [x] No other command's output changes: the fast tests of every port are green unchanged.
- [x] With a fake terminal, a unit test pins that the raw byte 9B in a value is written as `\x9b`, and as the byte with `--pass-terminal-escapes` (ADR-0415).
- [x] An ADR records how the bytes are carried and what happens to ADR-0141's note on invalid UTF-8.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each changed library.

## Notes

BL-632: the verbs and functions `utf8-to-latin1` and `latin1-to-utf8` need this too. `a=é` through `utf8-to-latin1` writes the byte `E9` in mlr and `C3 A9` in snip, and the byte `E9` through `latin1-to-utf8` gives `é` in mlr. `Utf8ToLatin1` in `EncodingFunctions` (ADR-0115) can then give the lone surrogates of ADR-0242, and the line in `KnownDifferences.txt` goes.

BL-469: a DSL error shows the token text, so mlr shows one U+FFFD for each bad byte: a program file with `E2 82` cut short gives two and `F0 9F 98` gives three, where snip's decoder gives one. Half a surrogate pair on a Windows command line gives three in mlr and one in snip, because .NET replaces it before `Main` runs. A line in `KnownDifferences.txt` names this task.

ADR-0415 (BL-732): once a raw byte is carried, a raw C1 control (`9B`, CSI) in a file would reach the terminal, as in mlr; today U+FFFD stops it. So at a terminal a byte 80 to 9F that is not UTF-8 is written as `\x9b` wherever ADR-0415 has a C1 control written as text; to a pipe or a file it stays the byte.

- 2026-12-24 (BL-928): Raised from Low to Normal, because it meets the rule of ADR-0395: it damages text that is not UTF-8.

- 2026-12-24: Done with one encoding, `MillerTextEncoding`, put on every input and output of `snip data` (ADR-0420). `Snip.Console` did not change: the command
  takes the streams under its readers and writers. mlr's JSON reader itself turns such a byte into U+FFFD, so `-I` still refuses that in JSON input and
  keeps the file. At a terminal off Windows, NIDX, comments and messages now send a raw 80 to 9F as mlr does, until BL-941, which says so.
- 2026-12-24: A UTF-8 CSV file of 36 MB through `cat`, five runs each: 3.4 to 5.0 s before, 3.3 to 5.2 s after.
- 2026-12-24: Checked with the pinned mlr: 2,749 differential tests pass, and at a Linux pseudo-terminal the byte 9B is `\x9b` in DKVP, JSON, XTAB, CSV and PPRINT.
- 2026-12-24: Taken over after a restart. The review found one more fault, fixed with a unit test: a valid character whose UTF-16 halves came in two
  writes would have reached the .NET API, the MCP server or a Windows console as U+FFFD.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Meets the rule of ADR-0395, so Normal; see Notes (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: 2f06fae5 d66c5317 ae159272 31b7fd90 ea88a1d3.
- 2026-12-24: Doing -> Done. Bytes that are not UTF-8 go through snip data unchanged (ADR-0420).
