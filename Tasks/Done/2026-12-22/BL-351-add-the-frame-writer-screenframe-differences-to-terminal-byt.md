---
id: BL-351
title: Add the frame writer: ScreenFrame differences to terminal bytes
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-394, BL-350]
touches: [Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Output, Original/Fzf/Snip.Fzf.Terminal.UnitTests/Output]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-351 — Add the frame writer: ScreenFrame differences to terminal bytes

## Goal

`FzfFrameWriter` writes only what changed between the previous and the next `ScreenFrame` as escape bytes a real terminal draws correctly, so the finder redraws cheaply and flicker-free.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/tui/) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). The measured fzf frame wraps its changes in synchronized output (`ESC[?2026h` ... `ESC[?2026l`), hides the cursor while drawing and puts it back at the prompt (`ESC[?25l`, `ESC[?25h`), disables wrapping (`ESC[?7l`), moves with `ESC[nA/B`, `ESC[nG` and `\r`, and clears with `ESC[K`. It does not have to reproduce fzf's bytes (ADR-0161 compares screens), only a screen that equals the frame: use `AnsiScreen` (BL-350) in its own tests. Cover: the first full frame, a one-cell change, a changed style only, a wide character, a shorter line (erase to end), a taller or shorter frame, a resize (full redraw), colours at each depth (ANSI 16, 256, RGB, none for `NO_COLOR`), and entering and leaving the alternate screen. Output goes through a `Stream` or the `IFzfTerminal.Write` seam as one buffered write per frame.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Terminal.UnitTests/Output` pin the bytes for each case above on a small frame.
- [x] A round trip test feeds the writer's bytes to `AnsiScreen` for ten generated frames and gets each frame back.
- [x] `dotnet build Snip.Fzf.Terminal.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Terminal.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Terminal.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Text.Rune`, `System.Globalization.StringInfo` (grapheme clusters), `System.Threading.Channels` for the event queue. Pure data and logic only in this task; nothing touches the console.

- 2026-12-18 (BL-351 run): `Output/FzfFrameWriter` (+ `.Rows.cs`), `FrameCursor`, internal `SgrSequence`. Decisions, within ADR-0161: cursor moves are relative to the frame (`ESC[nA/B`, `ESC[nG`, CR), as fzf's light renderer, so the inline mode task can draw a frame from any row; a whole redraw (first frame, other size, `Invalidate`, after entering or leaving the alternate screen) homes with `ESC[H` on the alternate screen, else returns to the frame's first row (CR when the cursor is unknown), then `ESC[0m ESC[J`. Each row draws one span from its first to its last changed cell, then `ESC[K` in the default style when the row now ends sooner. Every SGR starts with a reset (`ESC[0;...m`). Colours are written as fzf's csiColor does (0-7 as 30-37, 8-15 as 90-97, 16-255 as 38;5;n, RGB as 38;2;r;g;b) at every depth except `None`, which drops colours and keeps attributes: the theme, not the writer, picks colours the terminal has. A `ScreenCell.Continuation` is drawn by the wide cell to its left. Replaying the bytes through `AnsiScreen` gives each frame back (pinned cases plus 3x10 generated frames, alternate, primary and no-colour).

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 4f70ab14 ec02969f 3f985e1c.
- 2026-12-18: Doing -> Done. FzfFrameWriter turns ScreenFrame differences into synchronized terminal bytes that AnsiScreen replays back to each frame
