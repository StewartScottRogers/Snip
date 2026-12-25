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
completed:
---
# BL-640 — Carry bytes that are not valid UTF-8 through snip data as mlr does

## Goal

`snip data` reads and writes a byte that is not valid UTF-8 as the same byte, as mlr 6.24.0 does.

## Context

Found in BL-621. Input is decoded as UTF-8 with U+FFFD for each bad byte (ADR-0141, `MillerDiskFiles`), so the byte is lost. Measured with mlr 6.24.0: `a=<FF>` read with `--idkvp --ojson cat` writes `FF` inside the JSON string, `--icsv --odkvp --ofs <backslash>xff` writes `FF` between fields, and `--idkvp --ifs <backslash>xff` splits at `FF`. snip writes `EF BF BD` for the first two and does not split in the third. ADR-0242 already holds such a separator byte as a lone surrogate (U+DC80 to U+DCFF); an encoding that does the same for input and turns it back into the byte on output would close all three. Standard input and output belong to `Snip.Console`, which every command shares, so the other commands must keep their bytes.

## Acceptance criteria

- [ ] The three cases in Context, from standard input and from a file, match mlr 6.24.0 byte for byte in a new differential test class.
- [ ] No other command's output changes: the fast tests of every port are green unchanged.
- [ ] With a fake terminal, a unit test pins that the raw byte 9B in a value is written as `\x9b`, and as the byte with `--pass-terminal-escapes` (ADR-0415).
- [ ] An ADR records how the bytes are carried and what happens to ADR-0141's note on invalid UTF-8.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each changed library.

## Notes

BL-632: the verbs and functions `utf8-to-latin1` and `latin1-to-utf8` need this too. `a=é` through `utf8-to-latin1` writes the byte `E9` in mlr and `C3 A9` in snip, and the byte `E9` through `latin1-to-utf8` gives `é` in mlr. `Utf8ToLatin1` in `EncodingFunctions` (ADR-0115) can then give the lone surrogates of ADR-0242, and the line in `KnownDifferences.txt` goes.

BL-469: a DSL error shows the token text, so mlr shows one U+FFFD for each bad byte: a program file with `E2 82` cut short gives two and `F0 9F 98` gives three, where snip's decoder gives one. Half a surrogate pair on a Windows command line gives three in mlr and one in snip, because .NET replaces it before `Main` runs. A line in `KnownDifferences.txt` names this task.

ADR-0415 (BL-732): once a raw byte is carried, a raw C1 control (`9B`, CSI) in a file would reach the terminal, as in mlr; today U+FFFD stops it. So at a terminal a byte 80 to 9F that is not UTF-8 is written as `\x9b` wherever ADR-0415 has a C1 control written as text; to a pipe or a file it stays the byte.

- 2026-12-24 (BL-928): Raised from Low to Normal, because it meets the rule of ADR-0395: it damages text that is not UTF-8.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Meets the rule of ADR-0395, so Normal; see Notes (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: 2f06fae5 d66c5317 ae159272 31b7fd90 ea88a1d3.
