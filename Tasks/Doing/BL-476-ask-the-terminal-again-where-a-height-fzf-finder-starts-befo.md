---
id: BL-476
title: Ask the terminal again where a --height fzf finder starts before a click in Snip.Fzf.Finder
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-378]
touches: [Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderScreen.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Settings/FzfMousePart.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Settings/FzfMousePartTests.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderScreenTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-476 — Ask the terminal again where a --height fzf finder starts before a click in Snip.Fzf.Finder

## Goal

Under `--height`, a click selects the row under the pointer after the terminal was resized or the finder's lines moved, as in fzf 0.76.0.

## Context

`FzfFinderScreen.TopRow` is the row the terminal gave at the start, and `FzfMousePart` subtracts it from every mouse row. fzf asks again (`checkOffset` in `src/tui/light.go` v0.76.0, MIT, ADR-0003): before a mouse event, when the size changed or a redraw may have moved its lines, it sends the cursor position request and handles input that arrives meanwhile in order after the reply. Without a reply it turns the mouse off; when its area starts above the screen it ignores the event. Not while zoomed or full screen.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Finder.UnitTests/Settings` with `ScriptedTerminal` pin: a click after a resize asks for the position and selects the row by the new answer, a second click does not ask again, keys typed before the answer are handled after the click, no answer turns the mouse off, and a negative row ignores the event.
- [ ] `dotnet build Snip.Fzf.Finder.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Finder.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Finder.UnitLibrary` passes every gate.

## Notes

Found by BL-382.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 59c5e3f0 62a432c8.
