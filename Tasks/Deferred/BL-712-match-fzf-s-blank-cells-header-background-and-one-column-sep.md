---
id: BL-712
title: Match fzf's blank cells, header background and one-column separator around the list in Snip.Fzf.Render
priority: Low
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Render.UnitLibrary/Sections, Original/Fzf/Snip.Fzf.Render.UnitTests/Sections, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Theme, Original/Fzf/Snip.Fzf.Render.UnitTests/Theme, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderLook.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-712 — Match fzf's blank cells, header background and one-column separator around the list in Snip.Fzf.Render

## Goal

The small differences BL-433 measured around the list, none of them about inline sections, are gone: Snip's cells equal fzf 0.76.0's.

## Context

Measured on 2026-12-23 with the pinned fzf 0.76.0 on a pseudo-terminal of 40 columns by 16 rows, input `item01` to `item30`, both programs' screens replayed through `AnsiScreen`:

- `--list-border` on 12 columns by 9 rows: fzf shows `30/30─`, a separator of one column; Snip shows none.
- `--color=list-bg:5 --header=H`: fzf draws the header's letters on the default background and the blanks around them on colour 5; Snip draws both on colour 5.
- `--color=header-bg:1 --header-lines=3 --header-lines-border=none`: fzf fills the header lines with colour 1; Snip leaves them on the default background. fzf counts that `none` as a header section (its phantom border), `FzfFinderLook.StyleSettingsOf` does not.
- `--color=header-bg:1 --header=H --header-border=line --list-border`: fzf fills the header window's last column too; Snip leaves it.
- `--no-scrollbar --list-border`: fzf prints the last list column in the list's colours; Snip leaves it in the border's, which shows only when that style has an attribute such as underline.
- `--list-border --footer=F` on 1 to 3 columns: the cursor is on another cell.

On a screen where a preview above leaves the reverse layout's list no rows, fzf moves its cursor off the screen and draws every later row shifted; that is not worth matching.

## Acceptance criteria

- [ ] For each command line under Context, a test in `Snip.Fzf.Render.UnitTests` or `Snip.Fzf.Finder.UnitTests` pins the cells fzf 0.76.0 showed, or Notes says why the difference stays.
- [ ] `dotnet test Snip.Fzf.Render.UnitTests --filter TestCategory!=Integration` is green and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Render.UnitLibrary,Snip.Fzf.Finder.UnitLibrary` passes every gate.

## Notes

Filed by BL-433.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
