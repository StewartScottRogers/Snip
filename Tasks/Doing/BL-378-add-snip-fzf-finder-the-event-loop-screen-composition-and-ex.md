---
id: BL-378
title: Add Snip.Fzf.Finder: the event loop, screen composition and exit semantics
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-394, BL-351, BL-352, BL-355, BL-356, BL-370, BL-371, BL-372, BL-364, BL-365, BL-367, BL-359]
touches: [Snip.slnx, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Snip.Fzf.Finder.UnitLibrary.csproj, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Output, Original/Fzf/Snip.Fzf.Finder.UnitTests/Snip.Fzf.Finder.UnitTests.csproj, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop, Original/Fzf/Snip.Fzf.Finder.UnitTests/Output]
model: opus
requirement: none
created: 2026-12-18
completed:
---
# BL-378 — Add Snip.Fzf.Finder: the event loop, screen composition and exit semantics

## Goal

`Original/Fzf/Snip.Fzf.Finder.UnitLibrary` exists with `FzfFinder.RunAsync`: it runs the finder loop over an `IFzfTerminal`, candidates from a source and a clock, draws the screen from the Render painters, dispatches keys through `FzfKeymap`, and returns fzf's exit code with the selection written exactly as fzf does.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/core.go, src/terminal.go) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); measure on a pseudo-terminal (ADR-0161). The Finder composes the Terminal, Session, Render, Actions, Process and Source parts and holds no rule of its own that a part could hold. Add the projects with `.claude/skills/new-project/SKILL.md` (references all the part libraries). One loop reads one queue of events; matching runs in the background and a redraw happens at most as often as fzf redraws (a short coalescing delay, measured). Implement the service interfaces the Actions groups of BL-370, BL-371 and BL-372 define (movement, query, selection). Exit: Enter or `accept` prints the selected items (or the current one) to standard output, one per line or NUL with `--print0`, after `--print-query`'s query and `--expect`'s key line, with `--accept-nth`, `--with-nth` and `--ansi` handling as the headless mode prints (`FzfFilterItem`'s printed bytes), exit 0; Esc, ctrl-c, ctrl-g, ctrl-q abort with 130; accept with no items 1; `--select-1` and `--exit-0` exit when the input ends with one or no match; `--query` starts with that text; `--height` runs inline through `FzfInlineScope` (BL-352) and clears on exit, full height uses the alternate screen; a resize redraws; `--no-clear`, `--sync`, `--header-lines`, `--read0`. Preview, execute, history and the settings and display services are BL-379 to BL-382's.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Finder.UnitTests/Loop` and `/Output` pin, with a scripted terminal: typing a query shows the filtered list; arrows and enter accept the second match with exit 0 and the printed bytes; Esc exits 130 with no output; no match then enter exits 1; `--select-1`, `--exit-0`, `--print-query`, `--expect` and `--print0` outputs; `--query` preset; a resize redraw; input arriving after start updating the list; and the final `ScreenFrame` for one fixed scenario equals the same scenario's frame measured on the pinned fzf through `AnsiScreen` (command and date in a comment).
- [ ] No test sleeps: a manual `TimeProvider` drives every timer.
- [ ] `dotnet build Snip.Fzf.Finder.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Finder.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Finder.UnitLibrary` passes every gate.

## Notes

From BL-416: implement every member of `IFzfDispatchState`, `IsTrackBlocked`, `UnblockTrack`, `IsInputHidden` and `RestoreQuery` included; their defaults hold no action back.

BCL survey: `System.Threading.Channels` for the one event queue (key, resize, items arrived, matcher done, timer, preview done), `System.Threading.Tasks`, `TimeProvider` for every timer, `CancellationToken` throughout; the terminal, clock and process runner are injected, so units run with `ScriptedTerminal`, a manual `TimeProvider` and `ScriptedProcessRunner`. Hand-built: the loop and its redraw throttling are fzf's own behaviour.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 8c766968 a8d0cd52 62a432c8.
