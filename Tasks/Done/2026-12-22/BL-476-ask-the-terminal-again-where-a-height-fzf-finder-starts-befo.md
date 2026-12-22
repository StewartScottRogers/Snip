---
id: BL-476
title: Ask the terminal again where a --height fzf finder starts before a click in Snip.Fzf.Finder
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-378]
touches: [Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderScreen.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Settings/FzfMousePart.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Settings/FzfMousePartTests.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Settings/FzfMousePartTests.TopRow.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderScreenTests.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfTerminalReader.cs, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Output/FzfFrameWriter.cs, Original/Fzf/Snip.Fzf.Terminal.UnitTests/Output/FzfFrameWriterTests.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-22
---
# BL-476 — Ask the terminal again where a --height fzf finder starts before a click in Snip.Fzf.Finder

## Goal

Under `--height`, a click selects the row under the pointer after the terminal was resized or the finder's lines moved, as in fzf 0.76.0.

## Context

`FzfFinderScreen.TopRow` is the row the terminal gave at the start, and `FzfMousePart` subtracts it from every mouse row. fzf asks again (`checkOffset` in `src/tui/light.go` v0.76.0, MIT, ADR-0003): before a mouse event, when the size changed or a redraw may have moved its lines, it sends the cursor position request and handles input that arrives meanwhile in order after the reply. Without a reply it turns the mouse off; when its area starts above the screen it ignores the event. Not while zoomed or full screen.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Finder.UnitTests/Settings` with `ScriptedTerminal` pin: a click after a resize asks for the position and selects the row by the new answer, a second click does not ask again, keys typed before the answer are handled after the click, no answer turns the mouse off, and a negative row ignores the event.
- [x] `dotnet build Snip.Fzf.Finder.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Finder.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Finder.UnitLibrary` passes every gate.

## Notes

Found by BL-382.
- `touches` widened (no task in Doing held these): `FzfTerminalReader.cs` reads the answer and keeps what else arrives in order, `FzfFrameWriter.Cursor` says which row the terminal answers for, and the new cases have a file of their own.
- `FzfFinderScreen.FindTopRowAsync` asks (`ESC[G ESC[6n ESC[nG`) when the size changed, after a resize, `clear-screen`, leaving zoom or a command with a screen of its own; not after `execute-silent`. It waits 500 ms.
- Measured 2026-12-22 in WSL under `script` with a hand-answered terminal, fzf 0.76.0 beside this finder in a small host: the same request bytes, the same item selected after a resize, one request for two clicks, keys typed before the answer handled after the click, `ESC[?1000l ESC[?1002l ESC[?1006l` without an answer, and an answer above the screen ignored and asked again.
- One difference: when the terminal answered at the start but never said where the first row is, fzf counts rows from -1; this finder asks again at the first click.
- `Snip.Fzf.Finder.UnitLibrary/CLAUDE.md` is held by BL-380, so it does not mention this yet.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 59c5e3f0 62a432c8.
- 2026-12-22: Doing -> Done. Under --height the finder asks the terminal again where its first row is before a mouse event when it may have moved, as fzf 0.76.0 does, and turns the mouse off without an answer.
