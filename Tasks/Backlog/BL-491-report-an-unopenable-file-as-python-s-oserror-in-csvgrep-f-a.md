---
id: BL-491
title: Report an unopenable file as Python's OSError in csvgrep -f and csvpy
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-478]
touches: [Original/Csvkit/Snip.Csvkit.Csvgrep.UnitLibrary/MatchFile.cs, Original/Csvkit/Snip.Csvkit.Csvgrep.UnitTests/CsvgrepToolTests.cs, Original/Csvkit/Snip.Csvkit.Csvpy.UnitLibrary/CsvpyFileOpening.cs, Original/Csvkit/Snip.Csvkit.Csvpy.UnitTests/CsvpyToolTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-491 — Report an unopenable file as Python's OSError in csvgrep -f and csvpy

## Goal

`snip csv csvgrep -f` and `snip csv csvpy`, given a file name the system cannot open, report it as Python does instead of ending `snip` with an unhandled .NET exception.

## Context

BL-478 fixed this for the input file every tool reads, in `PythonOpenError.From` (`Snip.Csvkit.Arguments`, `Input/`, ADR-0184). `MatchFile.ReadBytes` (csvgrep) and `CsvpyFileOpening.Open` (csvpy) hold their own older copy, which translates only a missing file, a denied one and a directory: on Windows `csvgrep -c 1 -f q*.txt data.csv` with no match throws an unhandled `IOException`. Replace both copies with `PythonOpenError.From`; `MatchFile` puts its message inside `FileType`'s `can't open` text.

## Acceptance criteria

- [ ] Unit tests over a fake `OpenFile` pin the standard error and exit code of `csvgrep -f` and of `csvpy` for an `IOException` with HResult 0x8007007B (an invalid name).
- [ ] Neither file words an `[Errno` message itself.
- [ ] Snip.Csvkit.Csvgrep.UnitLibrary and Snip.Csvkit.Csvpy.UnitLibrary meet the coverage and complexity gates.

## Notes

## Log

- 2026-12-22: Created.
