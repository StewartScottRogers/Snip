---
id: BL-059
title: Port ripgrep's file type table (-t, -T, --type-add, --type-clear, --type-list) into Snip.Ripgrep.Options
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.Options.UnitLibrary/FileTypes, Original/Ripgrep/Snip.Ripgrep.Options.UnitTests/FileTypes]
requirement: none
created: 2026-12-17
completed:
---
# BL-059 — Port ripgrep's file type table (-t, -T, --type-add, --type-clear, --type-list) into Snip.Ripgrep.Options

## Goal

Snip.Ripgrep.Options holds ripgrep 16.0.0's built-in file type table, applies -t, -T, --type-add and --type-clear, and formats --type-list exactly as rg does.

## Context

Measured in Documentation/Product/Upstreams/Ripgrep.md: `rg --type-list` prints 231 lines, `ada: *.adb, *.ads` first; `-t nosuchtype` prints `rg: unrecognized file type: nosuchtype`, exit 2. ripgrep's table is the ignore crate's default_types.rs (MIT). Keep the code in the FileTypes subfolders so BL-058 runs in parallel.

## Acceptance criteria

- [ ] A unit test compares the --type-list text Snip produces with the 231 lines of rg 16.0.0's `rg --no-config --type-list`, captured into a test fixture file.
- [ ] Unit tests cover --type-add (including `include:`), --type-clear, -t and -T selecting and rejecting paths, and the unrecognized-type error text.
- [ ] The library meets the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30 (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 7ca90557 9ccd73c4 5970ef41.
