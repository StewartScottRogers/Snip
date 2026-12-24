---
id: BL-901
title: Match bytes with snip search --no-unicode as rg does
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-506]
touches: [Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Matcher.UnitTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-24
completed:
---
# BL-901 — Match bytes with snip search --no-unicode as rg does

## Goal

`snip search --no-unicode` matches bytes where rg 16.0.0 does.

## Context

Found in BL-506, measured on rg 16.0.0 (Windows). On `é`, `--no-unicode -o -P '\W'`, `'\D'` and `'.'` match each of the two bytes, and `--no-unicode -P '\xC3'` finds the first; snip matches characters, so it finds one match, and refuses numbers from 80 to FF, characters past 7F in a class and repeated ones. `--no-unicode -P '\pL'` takes a byte for the character of that number. The default engine matches bytes too, for instance with `--no-unicode -o .`. BL-505 and BL-179 cover what the default engine refuses with `--no-unicode`: do them first or together. A text decoded as Latin-1 would let .NET match bytes, if the offsets are mapped back.

## Acceptance criteria

- [ ] Each command line in Context gives rg 16.0.0's output in a unit test, with both engines where both are named.
- [ ] ADR-0034 and KnownDifferences.txt no longer list the difference.
- [ ] The changed library meets the quality gates (Measure-CodeQuality.ps1).

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
