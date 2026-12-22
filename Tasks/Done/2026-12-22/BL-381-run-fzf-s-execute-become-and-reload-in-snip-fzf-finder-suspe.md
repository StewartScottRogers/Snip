---
id: BL-381
title: Run fzf's execute, become and reload in Snip.Fzf.Finder: suspend the screen, run, resume
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-378, BL-374, BL-357, BL-361]
touches: [Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Execution, Original/Fzf/Snip.Fzf.Finder.UnitTests/Execution, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Settings/FzfRunTimeSettings.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Keymap, Original/Fzf/Snip.Fzf.Actions.UnitTests/Keymap, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfAnsiCodes.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Layout, Original/Fzf/Snip.Fzf.Render.UnitTests/Layout, Original/Fzf/Snip.Fzf.Process.UnitLibrary/Running, Original/Fzf/Snip.Fzf.Process.UnitTests/Running, Original/Fzf/Snip.Fzf.Process.UnitLibrary/CLAUDE.md, Documentation/Planning/Decisions/ADR-0177-a-command-of-fzf-s-finder-gets-the-terminal-by-name-and-become-runs-it-as-a-child.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-381 — Run fzf's execute, become and reload in Snip.Fzf.Finder: suspend the screen, run, resume

## Goal

`execute`, `execute-silent`, `become` and `reload` run through the finder: the terminal is handed to the child for `execute` and `become` and taken back after, and `reload` swaps the candidates.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/core.go, src/terminal.go) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); measure on a pseudo-terminal (ADR-0161). The Finder composes the Terminal, Session, Render, Actions, Process and Source parts and holds no rule of its own that a part could hold. ADR-0161: `execute` leaves the alternate screen (or the inline area), restores cooked mode, runs the child with the terminal inherited, then re-enters raw mode and redraws; `execute-silent` runs it with no screen change and discards its output; `become` runs the child and the finder then exits with the child's exit code (126 permission denied, 127 command not found, as Fzf.md's Exit codes table), leaving the terminal restored; `reload` and `reload-sync` start `FzfCommandSource` (BL-361) and keep the cursor and marks as fzf does (measured). Implement the services of BL-374's Commands actions.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Finder.UnitTests/Execution` pin the bytes written to the scripted terminal around an `execute` (leave, restore, resume), `execute-silent` leaving the screen untouched, `become` with exit codes 0, 3, 126 and 127, and `reload` keeping the cursor on the same item when it still exists.
- [x] `dotnet build Snip.Fzf.Finder.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Finder.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Finder.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Threading.Channels` for the one event queue (key, resize, items arrived, matcher done, timer, preview done), `System.Threading.Tasks`, `TimeProvider` for every timer, `CancellationToken` throughout; the terminal, clock and process runner are injected, so units run with `ScriptedTerminal`, a manual `TimeProvider` and `ScriptedProcessRunner`. Hand-built: the loop and its redraw throttling are fzf's own behaviour.

From BL-374: implement `IFzfCommandRequests`. The Commands and Preview section of the Actions CLAUDE.md has the measured standard streams of each command; `execute` with a redirected standard output or error writes to the terminal, which `FzfOutputMode` cannot say yet.

`touches` grew on 2026-12-21, no task in Doing holding the files: what a command sees of the finder (`{fzf:action}`,
`FZF_*`) needs the dispatcher's last action, the layout's area, `FzfAnsiCodes` and the loop's keys; lending the terminal
needs the loop's screen and reader; a child on the terminal needs process modes that say so.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 0a91417e 62a432c8.
- 2026-12-22: Doing -> Done. execute, execute-silent, become, reload and reload-sync run through the finder; every gate passes
