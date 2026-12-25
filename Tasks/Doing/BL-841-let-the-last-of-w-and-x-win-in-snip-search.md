---
id: BL-841
title: Let the last of -w and -x win in snip search
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-485]
touches: [Original/Ripgrep/Snip.Ripgrep.Options.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Options.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-841 — Let the last of -w and -x win in snip search

## Goal

Of `-w` and `-x` in one command line, `snip search` follows the last one, as rg 16.0.0 does.

## Context

Found in BL-485. On a file with the line `word word`, `rg -x -w -c word` prints 1 and `rg -w -x -c word` finds nothing. snip lets `-x` win in
either order (`RipgrepInputAndSearchFlags`; `--binary` and `--text` there undo one another in the same way). `-w` and `-x` can also come from the
config file, which is read first.

## Acceptance criteria

- [ ] `-x -w -c word` and `-w -x -c word` on that file give rg 16.0.0's output and exit code in unit tests.
- [ ] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: a89aa0f6 db405df1.
