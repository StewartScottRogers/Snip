---
id: BL-594
title: Carry --ansi colour state across lines in snip fuzzy's interactive list, as fzf does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-406]
touches: [Original/Fzf/Snip.Fzf.Session.UnitLibrary/Items, Original/Fzf/Snip.Fzf.Session.UnitTests/Items, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfFilterItem.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfCarriedBackground.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfListEntries.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfListEntriesTests.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/List/FzfListItem.cs, Original/Fzf/Snip.Fzf.Render.UnitTests/List]
requirement: none
created: 2026-12-22
completed:
---
# BL-594 — Carry --ansi colour state across lines in snip fuzzy's interactive list, as fzf does

## Goal

The interactive list of `snip fuzzy --ansi` draws a colour left open at the end of one line on the lines after it, as the pinned fzf 0.76.0 does.

## Context

Found by BL-406 by reading the code; the finder has not been measured, so measure the pinned fzf first. fzf's `ansiProcessor` (`src/core.go`, MIT, ADR-0049) starts each line from the colour state the line before ended with (`lineAnsiState`), in the finder as in `--filter`. In Snip each item is built and drawn alone: `FzfSessionItem.Create` calls the one-record `FzfFilterItem.Create`, and `FzfListEntries.Plain` calls `FzfListItem.FromAnsi`, which starts with no colour.

BL-406 carries the background for the filter (`FzfCarriedBackground`, `FzfFilterItem.CreateAll`), which decides the trailing blanks `--with-nth` keeps. Drawing needs the whole state (foreground, background, underline, attributes, link). With `--with-nth`, the first field of a line of two or more fields starts from the state two lines back (`prevLineAnsiState`), so the colour returns on every other line. Check in fzf's source what `reload` and `change-with-nth` do to the carried state.

## Acceptance criteria

- [ ] A test in `Snip.Fzf.Session.UnitTests/Items` or `Snip.Fzf.Finder.UnitTests/Loop/FzfListEntriesTests.cs` pins the colours of a line after one that left a colour open, with and without `--with-nth`, measured first with the pinned fzf.
- [ ] The match text of a finder item after a line that left a background colour open keeps its trailing blanks as `snip fuzzy -f` does, pinned by a test in `Snip.Fzf.Session.UnitTests/Items`.
- [ ] The fast tests of every changed project are green and `Measure-CodeQuality.ps1` passes every gate for every changed library.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 5e1ee40e 105f516f 8ba868ba.
