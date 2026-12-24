---
id: BL-749
title: Report a blank or NUL-holding input file name in every csvkit tool as Python does
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-508, BL-509]
touches: [Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/CsvkitInputFile.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Input/CsvkitInputFileTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-749 — Report a blank or NUL-holding input file name in every csvkit tool as Python does

## Goal

Every `snip csv` tool given a blank input file name, or one holding NUL, reports Python's error and exits 1 instead of ending `snip` with an unhandled .NET `ArgumentException`.

## Context

`CsvkitInputFile.ReadAllBytes` translates `IOException` and `UnauthorizedAccessException` only. .NET throws `ArgumentException` for a name holding NUL on every platform and for a blank one (`" "`) on Windows. BL-509 fixed this for `csvgrep -f` and `csvpy`; ADR-0300 holds the measured answers: `FileNotFoundError: [Errno 2] No such file or directory: ' '` and `ValueError: embedded null character`. `CsvpyFileOpening.Open` shows the mapping.

## Acceptance criteria

- [ ] Unit tests in `CsvkitInputFileTests` pin the exception's type and message for a name holding NUL on every platform, and for a blank name over a fake `openFile` that throws `ArgumentException`.
- [ ] Snip.Csvkit.Arguments.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: e4531669 a7d6ebd3.
