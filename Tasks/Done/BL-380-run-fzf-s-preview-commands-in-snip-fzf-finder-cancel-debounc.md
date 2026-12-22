---
id: BL-380
title: Run fzf's preview commands in Snip.Fzf.Finder: cancel, debounce, scroll state and redraw
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-378, BL-368, BL-374, BL-358, BL-454]
touches: [Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Preview, Original/Fzf/Snip.Fzf.Finder.UnitTests/Preview, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderLoop.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderPart.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderStart.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderPartTests.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/ObservedTerminal.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/RecordingPart.cs, Original/Fzf/Snip.Fzf.Render.UnitLibrary/Preview/FzfPreviewIndexControl.cs, Original/Fzf/Snip.Fzf.Render.UnitTests/Preview/FzfPreviewIndexControlTests.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-380 — Run fzf's preview commands in Snip.Fzf.Finder: cancel, debounce, scroll state and redraw

## Goal

The finder shows `--preview` output: it runs the command for the current item, cancels it when the cursor moves, draws the output in the preview window and keeps the scroll state the preview actions change.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/core.go, src/terminal.go) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); measure on a pseudo-terminal (ADR-0161). The Finder composes the Terminal, Session, Render, Actions, Process and Source parts and holds no rule of its own that a part could hold. Translate the preview runner of `src/terminal.go` (`startPreviewer`, the preview delay, the cache of previews per item, killing a running preview, `FZF_PREVIEW_LINES` and `FZF_PREVIEW_COLUMNS`, the item with no preview, `change-preview` and `change-preview-window`, the `refresh-preview` action, a command that prints a lot, standard error shown in the preview as fzf shows it, measured) over `IFzfProcessRunner` and `FzfPreviewPainter`. Implement the preview services of BL-374's Preview actions.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Finder.UnitTests/Preview` with `ScriptedProcessRunner` and a manual clock pin: one run per settled cursor position, the previous run cancelled on movement, scroll actions changing the drawn offset, `toggle-preview`, `change-preview`, standard error handling, the environment and expanded command, and a frame of the preview window equal to the one measured on the pinned fzf through `AnsiScreen`.
- [x] `dotnet build Snip.Fzf.Finder.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Finder.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Finder.UnitLibrary` passes every gate.

## Notes

- From BL-368: `FzfPreviewPainter.Paint` returns whether the preview is scrollable, and fzf ignores scroll actions when it is not. Set `IsUnchanged` when redrawing the same output at the same offset. The runner supplies the spinner character and handles clear-screen codes. `FzfPreviewScrolling` works out the offsets.
- From BL-454: `FzfPreviewScrolling` takes the layout and the height, and its `Following` also the painter's `FzfPreviewSettings` and the width. `FzfPreviewWindow` of Snip.Fzf.Actions is made from `FzfPreviewWindowSettings` (was `FzfPreviewSettings`); the only `FzfPreviewSettings` left is the painter's in Snip.Fzf.Render. `FzfPreviewWindow` already asks `FzfPreviewScrolling` where a preview starts and scrolls to.

BCL survey: `System.Threading.Channels` for the one event queue (key, resize, items arrived, matcher done, timer, preview done), `System.Threading.Tasks`, `TimeProvider` for every timer, `CancellationToken` throughout; the terminal, clock and process runner are injected, so units run with `ScriptedTerminal`, a manual `TimeProvider` and `ScriptedProcessRunner`. Hand-built: the loop and its redraw throttling are fzf's own behaviour.

`touches` widened to the loop's part contract (`FzfFinderPart.StopAsync`, called however the finder ends, and `Show`, called before `start` is raised) and its tests: fzf lays the preview out before the `start` actions run, and `EndAsync` is skipped when the finder throws, which would leave a preview running. No task in Doing held those files.

`touches` widened to `FzfPreviewIndexControl` in Snip.Fzf.Render, new files: it splits a preview line at `ESC D` and works on columns as the painter does. No task in Doing held them.

fzf 0.76.0 keeps no cache of previews: going back to an item runs its command again.

From BL-374: implement `IFzfPreviewScreen` and `IFzfPreviewCommands`, make one `FzfPreviewWindow`, and set its `Text.LineCount`, `Text.Offset` and `Text.IsScrollable` as text arrives and is drawn. The Commands and Preview section of the Actions CLAUDE.md has the measured rules.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 1487074a 62a432c8.
- 2026-12-22: Doing -> Done. The finder runs, cancels, scrolls and draws the preview; gates pass; follow-ups BL-496 and BL-497.
