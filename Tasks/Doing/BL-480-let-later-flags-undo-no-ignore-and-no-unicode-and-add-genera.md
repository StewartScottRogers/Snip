---
id: BL-480
title: Let later flags undo --no-ignore and --no-unicode, and add --generate complete-nushell, in snip search
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-066]
touches: [Original/Ripgrep/Snip.Ripgrep.Options.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Options.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests]
requirement: none
created: 2026-12-22
completed:
---
# BL-480 — Let later flags undo --no-ignore and --no-unicode, and add --generate complete-nushell, in snip search

## Goal

Three option differences from rg 16.0.0 found in BL-066 are closed.

## Context

Measured on rg 16.0.0:
- `--files --no-ignore --ignore-vcs` leaves out git-ignored files again; snip lists them, because RipgrepSettings.NoIgnore hides the flags after it.
- `--generate complete-nushell` prints a script; snip says the choice is unrecognized. The other texts are in Snip.Ripgrep.UnitLibrary/Assets/Generate.
- Check also `--no-unicode` with `--pcre2-unicode` and `--no-pcre2-unicode` with `--unicode`: snip keeps two settings and combines them with OR.

## Acceptance criteria

- [ ] `--no-ignore` or `-u` followed by each `--ignore-*` flag selects rg 16.0.0's files in unit tests.
- [ ] `--generate complete-nushell` prints the pinned binary's text.
- [ ] The Unicode flags in either order behave as measured on rg 16.0.0, in unit tests.
- [ ] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 8982fe8f 2b161295 e030808b db405df1.
