---
id: BL-382
title: Keep fzf's run-time settings in Snip.Fzf.Finder: change, transform, toggle and mouse services
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-378, BL-373, BL-375, BL-376, BL-366, BL-380, BL-475]
touches: [Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Settings, Original/Fzf/Snip.Fzf.Finder.UnitTests/Settings, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfCandidates.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderDisplay.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderDrawer.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderList.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfMatchedOnlyList.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderRounds.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderRounds.Results.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderScreen.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderSearch.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderSession.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderViewBuilder.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfListEntries.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderListTests.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderScreenTests.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfListEntriesTests.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/Keys.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FinderRun.cs, Original/Fzf/Snip.Fzf.Session.UnitLibrary, Original/Fzf/Snip.Fzf.Session.UnitTests]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-382 — Keep fzf's run-time settings in Snip.Fzf.Finder: change, transform, toggle and mouse services

## Goal

The finder implements the settings, display and mouse services that BL-373, BL-375 and BL-376 define, so `change-prompt`, `toggle-wrap`, clicks and the rest take effect on screen.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/core.go, src/terminal.go) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); measure on a pseudo-terminal (ADR-0161). The Finder composes the Terminal, Session, Render, Actions, Process and Source parts and holds no rule of its own that a part could hold. `FzfRunTimeSettings` holds the mutable copy of the options the actions change (prompt, header, footer, labels, ghost, pointer, nth, with-nth, multi, wrap, multi-line, hscroll, raw, ignore-case, sort, search enabled, input hidden, header-first) and feeds the painters their next input record; `--with-nth` and `--nth` changes re-derive the items' match text (`FzfItemStore`, BL-354). Mouse clicks use the current layout (BL-364). Measure that each setting change redraws the frame as fzf does.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Finder.UnitTests/Settings` pin each change-* and toggle-* effect on the next frame through `ScriptedTerminal` and `AnsiScreen`, `change-with-nth` re-matching, and a click selecting a row.
- [x] `dotnet build Snip.Fzf.Finder.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Finder.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Finder.UnitLibrary` passes every gate.

## Notes

From BL-416: apply a finished `bg-transform` through `FzfActionDispatcher.DispatchBackgroundResultAsync`, so a tracked reload does not hold back its actions.

`touches` widened (2026-12-21; no task in Doing named these files): the loop and Snip.Fzf.Session held the option values for the whole run. `FzfItemStore.Change` builds the items again under other `--header-lines` or `--with-nth`, `FzfMatchRequest.Nth` searches other fields, `FzfMatchResult.Matches` and `FzfFinderList` give the `--raw` list, and `FzfFinderScreen.ZoomAsync` moves a `--height` finder to the alternate screen.

BCL survey: `System.Threading.Channels` for the one event queue (key, resize, items arrived, matcher done, timer, preview done), `System.Threading.Tasks`, `TimeProvider` for every timer, `CancellationToken` throughout; the terminal, clock and process runner are injected, so units run with `ScriptedTerminal`, a manual `TimeProvider` and `ScriptedProcessRunner`. Hand-built: the loop and its redraw throttling are fzf's own behaviour.

What `Settings/` holds: `FzfSettingsPart` (settings, display switches, background transforms, `--info-command`), `FzfScreenPart` (`clear-screen`, `bell`, `toggle-zoom`) and `FzfMousePart`. Measured on fzf 0.76.0 under tmux, 40x10:

- `change-pointer` replaces the `--gutter` of the other lines with blanks; the `--raw` gutter stays.
- `toggle-zoom` under `--height` raises `resize` each way, and the first screen comes back.
- `--info-command` runs again when the cursor, results or query change, not when only the query cursor moves. While reading, fzf also runs it for every spinner step; the finder does not.
- `FZF_NTH` for `-1..3` is `-1`.
- The context names actions fzf 0.76.0 does not have (`change-border`, `toggle-header-first`, `toggle-ignore-case`); none was made. `change-multi`, `toggle-sort`, `toggle-search`, `toggle-input` and `toggle-track` are served by the loop and pinned in `FinderSwitchesTests`.
- The tests run commands over a stand-in, `CommandServices`, until BL-381's services land; BL-475 removes it, draws `change-preview-label` and gives commands the changed `--nth` and `--with-nth`. BL-476 has mouse rows after a resize under `--height`.
- The one failing gate of the library is the branch coverage of `FzfFinderLoop.RunAsync` (83.33%), in a file BL-380 holds; BL-379's Notes say how to fix it. The first criterion lacks only `change-preview-label`, which needs the preview of BL-380 and comes with BL-475; every other change-* and toggle-* setting is pinned. Once both are done, check the criteria and move this to Done.
- Closed 2026-12-22: BL-475 removed the stand-in and draws `change-preview-label`, and the branch gate passes. `FinderSwitchesTests` also pins the remaining toggles and `change-query`, `change-preview` and `change-preview-window`, measured on fzf 0.76.0 under tmux.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 7a359dcf 62a432c8.
- 2026-12-22: Doing -> Blocked. Snip.Fzf.Finder.UnitLibrary fails the branch gate at FzfFinderLoop.RunAsync, BL-380's code in a file BL-380 holds; BL-380 clears it. change-preview-label is not drawn until BL-475 joins it to BL-380's preview
- 2026-12-22: Blocked -> Doing. Criteria at claim: 7a359dcf 62a432c8.
- 2026-12-22: Doing -> Done. every change-* and toggle-* action is drawn on the next frame as fzf 0.76.0 draws it, change-with-nth matches again, clicks select rows, and every gate passes
