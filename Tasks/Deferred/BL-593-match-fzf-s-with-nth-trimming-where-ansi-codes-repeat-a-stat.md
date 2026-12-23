---
id: BL-593
title: Match fzf's --with-nth trimming where --ansi codes repeat a state or erase to the line end
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfAnsiCodes.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfSgrBackground.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfCarriedBackground.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfFilterItem.cs, Original/Fzf/Snip.Fzf.Filter.UnitTests/FzfFilterTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-593 — Match fzf's --with-nth trimming where --ansi codes repeat a state or erase to the line end

## Goal

Under `--ansi`, `snip fuzzy -f` keeps or trims the blanks a `--with-nth` text ends with as the pinned fzf 0.76.0 does when a colour code repeats the state already set or `ESC [ K` ran under a background colour.

## Context

Found by BL-406. fzf is MIT (ADR-0049). Measured on 2026-12-22 with fzf 0.76.0 from Git Bash with `MSYS_NO_PATHCONV=1`, as `printf INPUT | fzf --ansi -f "'a\ " --with-nth=1.. -d ,`:

| Input | fzf | snip fuzzy |
|---|---|---|
| `a\033[41m\033[K\033[m \n` | prints `a `, exit 0 | nothing, exit 1 |
| `a\033[41m \033[41m\n` | nothing, exit 1 | prints `a `, exit 0 |

`FzfAnsiCodes.BackgroundScan` and `FzfSgrBackground` follow only whether a background is set. fzf's `extractColor` (`src/ansi.go`) ends a stretch of colour only when a code changes the whole state (foreground, background, underline, attributes, link, full-line background), and its last stretch stays unended when the text ends right after a code that changes nothing. `ESC [ K` stores the background as `lbg`, which a reset keeps, and `ansiProcessor` (`src/core.go`) then marks the end of the last stretch as background. `lbg` is cleared at the end of each line, so it never reaches the next one.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Filter.UnitTests/FzfFilterTests.cs` pin both measurements above (output and exit code), and one where the background was left open by the line before (`\033[41mx\na \033[41m\n` prints nothing, exit 1).
- [ ] `dotnet test Original/Fzf/Snip.Fzf.Filter.UnitTests --filter TestCategory!=Integration` is green and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Filter.UnitLibrary` passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
