---
id: BL-352
title: Support inline mode in Snip.Fzf.Terminal: the cursor position request and --height
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-394, BL-349, BL-350, BL-351]
touches: [Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Inline, Original/Fzf/Snip.Fzf.Terminal.UnitTests/Inline, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-352 — Support inline mode in Snip.Fzf.Terminal: the cursor position request and --height

## Goal

`FzfInlineScope` starts and ends fzf's non-fullscreen mode (`--height`): it asks the terminal for the cursor row, reserves lines below it by scrolling, and on exit clears them and leaves the cursor where fzf's would be.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). Measured in ADR-0161: fzf sends `ESC[6n` (cursor position) at start and waits for the answer with a timeout, then carries on. Translate the inline setup and teardown of `src/tui/light.go` (the `initialPosition`, scroll-to-make-room and restore paths) over `IFzfTerminal` and the decoder's cursor position event. Use a `TimeProvider`-based wait so tests run without sleeping. Cover: room available below the cursor, not enough room (scroll up), cursor on the last row, a terminal that never answers (the timeout), height given as lines, percent, `~` adaptive and negative forms (resolved by the size given by `FzfSizes`, BL-391, so take the resolved line count as a parameter here), and teardown clearing exactly the reserved lines.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Terminal.UnitTests/Inline` pin the bytes written and the final cursor position for each case above against `ScriptedTerminal`.
- [x] A test replays `FzfInlineScope` output through `AnsiScreen` and checks the primary screen holds the earlier text, the reserved lines are blank during the run and blank again afterwards.
- [x] `dotnet build Snip.Fzf.Terminal.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Terminal.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Terminal.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Threading.Tasks` and `TimeProvider` (inject it, no ambient clock); no console access in this task.

Measured 2026-12-18 on fzf 0.76.0 (linux_amd64, WSL) under `script`, 10 rows by 40 columns, answering `ESC[6n` on
the pty's input (none; `ESC[4;1R` twice; `ESC[4;6R` twice; `ESC[4;1R ESC[4;2R`): fzf 0.76.0 does not use the cursor
row to make room; it prints `LF ESC[G` once per line after the first (the terminal scrolls near the bottom), then
`ESC[J` first when clearing, modes on, `ESC[{n-1}A ESC[G ESC[K`, `ESC7` with `--no-clear`, and with the mouse on one
more `ESC[6n` for the area's top row. No answer in 500 ms turns the mouse off. A cursor not at column 0 adds a
leading `LF ESC[G` and on exit `ESC[A ESC[{col+1}G`. A second answer further right on the same row is rubbed out with
`BS space BS` per column. Exit: `ESC[{row}A CR ESC[J` (or `ESC8`) then modes off. Resolved lines on 10 rows: `--height 5`
5, `50%` 10, `~8` (3 items) 5, `-3` 7, `2 --min-height 4` 3, `1 --min-height 1` 3. The scope writes its setup as its
own synchronized update where fzf queues it with the first frame; the screen is the same. Touches widened to the
project CLAUDE.md for its Inline section (no other Doing task touches it). Paste mode always ends `ESC[?2004l`
because the decoder drops DECRPM: BL-414.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: feb5cd43 a1fed32c 3f985e1c.
- 2026-12-18: FzfInlineScope, FzfInlineOptions and CursorReportWait in Inline/ with 34 tests (bytes against ScriptedTerminal, AnsiScreen replays); 609 tests green, 100% line and branch, 0 failing members.
- 2026-12-18: Doing -> Done. FzfInlineScope starts and ends fzf's --height mode: cursor position queries with a 500 ms TimeProvider wait, room by line feeds, clear or --no-clear on exit
