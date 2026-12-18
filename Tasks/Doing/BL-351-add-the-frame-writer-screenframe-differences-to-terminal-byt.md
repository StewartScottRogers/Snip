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
completed:
---
# BL-351 — Add the frame writer: ScreenFrame differences to terminal bytes

## Goal

`FzfFrameWriter` writes only what changed between the previous and the next `ScreenFrame` as escape bytes a real terminal draws correctly, so the finder redraws cheaply and flicker-free.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/tui/) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). The measured fzf frame wraps its changes in synchronized output (`ESC[?2026h` ... `ESC[?2026l`), hides the cursor while drawing and puts it back at the prompt (`ESC[?25l`, `ESC[?25h`), disables wrapping (`ESC[?7l`), moves with `ESC[nA/B`, `ESC[nG` and `\r`, and clears with `ESC[K`. It does not have to reproduce fzf's bytes (ADR-0161 compares screens), only a screen that equals the frame: use `AnsiScreen` (BL-350) in its own tests. Cover: the first full frame, a one-cell change, a changed style only, a wide character, a shorter line (erase to end), a taller or shorter frame, a resize (full redraw), colours at each depth (ANSI 16, 256, RGB, none for `NO_COLOR`), and entering and leaving the alternate screen. Output goes through a `Stream` or the `IFzfTerminal.Write` seam as one buffered write per frame.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Terminal.UnitTests/Output` pin the bytes for each case above on a small frame.
- [ ] A round trip test feeds the writer's bytes to `AnsiScreen` for ten generated frames and gets each frame back.
- [ ] `dotnet build Snip.Fzf.Terminal.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Terminal.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Terminal.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Text.Rune`, `System.Globalization.StringInfo` (grapheme clusters), `System.Threading.Channels` for the event queue. Pure data and logic only in this task; nothing touches the console.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 4f70ab14 ec02969f 3f985e1c.
