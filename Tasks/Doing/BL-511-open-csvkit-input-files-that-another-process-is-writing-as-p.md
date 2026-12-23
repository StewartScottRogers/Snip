---
id: BL-511
title: Open csvkit input files that another process is writing, as Python does
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Input/CsvkitToolEnvironment.cs, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Input/CsvkitToolEnvironmentTests.cs, Original/Csvkit/Snip.Csvkit.UnitLibrary/CsvkitProcessEnvironment.cs, Original/Csvkit/Snip.Csvkit.UnitTests]
requirement: none
created: 2026-12-22
completed:
---
# BL-511 — Open csvkit input files that another process is writing, as Python does

## Goal

A csvkit tool reads a file that another process has open for writing, as csvkit does, instead of refusing it with `PermissionError`.

## Context

Found by BL-478. `CsvkitToolEnvironment.FromProcess` and `CsvkitProcessEnvironment` open files with `File.OpenRead`, which shares only reading. Measured on Windows 11: a file another process holds open for reading and writing with `FileShare.Read` makes `File.OpenRead` throw a sharing violation, while the C runtime's `_wopen`, which CPython's `open` calls, opens it. A log or an export still being written is the usual case. Off Windows .NET takes an advisory lock for `File.OpenRead`, which CPython never does, so a file another .NET process holds with `FileShare.None` gives errno 11 on Linux; check whether `FileShare.ReadWrite | FileShare.Delete` avoids that lock.

## Acceptance criteria

- [ ] A test on Windows opens a temporary file for writing with `FileShare.Read`, then reads it through each environment's `OpenFile`.
- [ ] Snip.Csvkit.Arguments.UnitLibrary and Snip.Csvkit.UnitLibrary meet the coverage and complexity gates.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 8d821094 9f655fc0.
