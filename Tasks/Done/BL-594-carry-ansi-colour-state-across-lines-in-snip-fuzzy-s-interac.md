---
id: BL-594
title: Carry --ansi colour state across lines in snip fuzzy's interactive list, as fzf does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-406]
touches: [Original/Fzf/Snip.Fzf.Session.UnitLibrary/Items, Original/Fzf/Snip.Fzf.Session.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Session.UnitTests/Items, Original/Fzf/Snip.Fzf.Filter.UnitLibrary, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Ansi, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Terminal.UnitTests/Ansi, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfListEntries.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfCandidates.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfListEntriesTests.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderCarriedColourCaptures.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderCarriedColourTests.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/List, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Preview, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Sections/FzfHeaderView.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Render.UnitTests/List, Original/Fzf/Snip.Fzf.Render.UnitTests/Preview, Documentation/Product/Upstreams/Fzf.md, Documentation/Planning/Decisions/ADR-0336-snip-fuzzy-carries-ansi-colour-between-lines-as-parsed-state-read-by-one-parser.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-594 — Carry --ansi colour state across lines in snip fuzzy's interactive list, as fzf does

## Goal

The interactive list of `snip fuzzy --ansi` draws a colour left open at the end of one line on the lines after it, as the pinned fzf 0.76.0 does.

## Context

Found by BL-406 by reading the code; the finder has not been measured, so measure the pinned fzf first. fzf's `ansiProcessor` (`src/core.go`, MIT, ADR-0049) starts each line from the colour state the line before ended with (`lineAnsiState`), in the finder as in `--filter`. In Snip each item is built and drawn alone: `FzfSessionItem.Create` calls the one-record `FzfFilterItem.Create`, and `FzfListEntries.Plain` calls `FzfListItem.FromAnsi`, which starts with no colour.

BL-406 carries the background for the filter (`FzfCarriedBackground`, `FzfFilterItem.CreateAll`), which decides the trailing blanks `--with-nth` keeps. Drawing needs the whole state (foreground, background, underline, attributes, link). With `--with-nth`, the first field of a line of two or more fields starts from the state two lines back (`prevLineAnsiState`), so the colour returns on every other line. Check in fzf's source what `reload` and `change-with-nth` do to the carried state.

## Acceptance criteria

- [x] A test in `Snip.Fzf.Session.UnitTests/Items` or `Snip.Fzf.Finder.UnitTests/Loop/FzfListEntriesTests.cs` pins the colours of a line after one that left a colour open, with and without `--with-nth`, measured first with the pinned fzf.
- [x] The match text of a finder item after a line that left a background colour open keeps its trailing blanks as `snip fuzzy -f` does, pinned by a test in `Snip.Fzf.Session.UnitTests/Items`.
- [x] The fast tests of every changed project are green and `Measure-CodeQuality.ps1` passes every gate for every changed library.

## Notes

- 2026-12-23: `touches` widened, no task in Doing naming the files: the list's colour code parser moved from `Snip.Fzf.Render/Preview` to `Snip.Fzf.Terminal/Ansi` so that the filter and the finder's items read colours with it too (ADR-0336), and `FzfCandidates` hands the colour on at a reload.
- Measured with fzf 0.76.0 (linux_amd64) in a Linux container on a pseudo-terminal of 10 rows by 40 columns, 21 inputs and option sets, `snip fuzzy` beside it, every cell of the last screen compared. Nineteen are equal: whole lines, matches, `--with-nth` fields and templates, `--header-lines`, `ESC[K`, unfinished sequences, `--read0`, `--wrap`, `--nth` colours, `fg:strip`, `change-with-nth`, `reload` and `reload-sync`, and `change-with-nth` after `--tail`.
- The two others: an underline style is drawn as a plain underline (BL-442), and the header after `change-with-nth` with `--tail` (BL-803).
- fzf keeps the state over `reload` and starts it again at `change-with-nth`.
- Links and underline colours and styles are not carried, because a cell does not hold them (BL-442).

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 5e1ee40e 105f516f 8ba868ba.
- 2026-12-23: Doing -> Done. snip fuzzy --ansi draws a colour left open on one line on the lines after it, across --with-nth, reload and change-with-nth, as fzf 0.76.0 does
