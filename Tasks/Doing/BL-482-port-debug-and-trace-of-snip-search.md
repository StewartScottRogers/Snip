---
id: BL-482
title: Port --debug and --trace of snip search
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-066]
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests]
requirement: none
created: 2026-12-22
completed:
---
# BL-482 — Port --debug and --trace of snip search

## Goal

`snip search --debug` and `--trace` print rg 16.0.0's messages to standard error, or the ones that make no sense in Snip are recorded as left out.

## Context

BL-066 refuses both with exit 2, although rg's own "No files were searched" message tells the user to run with --debug. The messages name Rust modules and source lines (`rg: DEBUG|ignore::walk|crates\ignore\src\walk.rs:1810: ignoring ...`); measure which are worth giving first.

## Acceptance criteria

- [ ] `--debug` tells for each skipped file which rule skipped it, in the words measured on rg 16.0.0, in unit tests.
- [ ] Both are gone from RipgrepUnportedOptions and from `snip --ai-help`'s refused list.
- [ ] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 970e3a89 4e5f45a5 db405df1.
