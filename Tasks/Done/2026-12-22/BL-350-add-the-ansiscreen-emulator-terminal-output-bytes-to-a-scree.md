---
id: BL-350
title: Add the AnsiScreen emulator: terminal output bytes to a ScreenFrame
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-394]
touches: [Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Screen, Original/Fzf/Snip.Fzf.Terminal.UnitTests/Screen]
model: opus
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-350 — Add the AnsiScreen emulator: terminal output bytes to a ScreenFrame

## Goal

`AnsiScreen` reads the bytes a program wrote to a terminal and keeps the screen's cells, so tests and the differential tests can compare what fzf and `snip fuzzy` left on screen without comparing raw bytes.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/tui/) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). ADR-0161 explains why: fzf's frames are timing-dependent cell diffs, so the final screen is what is compared. Implement a minimal VT emulator for the sequences fzf 0.76.0 emits (measured: `ESC[?1049h/l` alternate screen, `ESC[?2026h/l` synchronized output, `ESC[?7h/l` wrap, `ESC[?25h/l` cursor, `ESC[?1000h`, `1002`, `1006`, `2004` mouse and paste modes ignored, `ESC[6n` ignored, `ESC[nA/B/C/D`, `ESC[nG`, `ESC[r;cH`, `ESC[K`, `ESC[J`, `ESC[nL`, `ESC[nM`, `ESC[nS/T`, `ESC[s/u`, `ESC 7/8`, `\r`, `\n`, backspace, tab) plus SGR (`ESC[...m`: reset, bold, dim, italic, underline, reverse, strikethrough and their off codes, 30-37, 90-97, 38;5;n, 38;2;r;g;b, 39 and the 4x forms), with East Asian wide characters occupying two cells and combining marks joining the previous cell, and the cursor kept at the screen's end. Expose a reusable `SgrParser` (text with SGR codes to styled runs) for `--ansi` items and preview text. Unknown sequences are skipped whole. The screen has a size; writing past the bottom scrolls (inline mode leaves the alternate screen and the screen then holds what fzf printed).

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Terminal.UnitTests/Screen` feed the real bytes recorded from fzf 0.76.0 for the three-line example in ADR-0161 (copy them as a test resource; note the measurement date and command in the test) and assert the final alternate screen and the primary screen after `ESC[?1049l`.
- [x] Tests pin each sequence listed above, SGR code families, wide characters, combining marks, scrolling and an unknown sequence.
- [x] `SgrParser` has its own tests including 256-colour and RGB forms and a reset in mid-text.
- [x] `dotnet build Snip.Fzf.Terminal.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Terminal.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Terminal.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Text.Rune`, `System.Globalization.StringInfo` (grapheme clusters), `System.Threading.Channels` for the event queue. Pure data and logic only in this task; nothing touches the console.

- Delivered in `Screen/`: `AnsiScreen` (public; partial over `AnsiScreen.cs`, `.ControlSequences.cs`, `.Editing.cs`), `SgrParser` and `StyledRun` (public), and internal `AnsiSequenceDecoder` (UTF-8 and escape state machine, safe across chunks), `IAnsiSequenceReceiver`, `ControlSequence`, `SgrRunCollector`, `TerminalCellWidth` (wide ranges copied from `FzfDisplayWidth`, since this library references only the BCL).
- Measured 2026-12-18 in WSL with fzf 0.76.0 (96b2a980) under `script`, ADR-0161's command, with and without `--no-color`; the bytes are `FzfCapturedOutput.cs` (u8 literals, so the test project file needs no resource entry). fzf also sends `ESC[?2004$p` (DECRQM, a query, skipped) and `ESC[;1m` (an empty first SGR parameter, read as 0).
- Choices: erase fills with the current background (xterm-256color has bce); a combining mark joins only the cell just printed (dropped after any control or sequence); a wide character that does not fit with wrap off is dropped; a CSI with a colon or misplaced marker, or longer than 256 bytes, is skipped whole; `ESC c` is not emitted by fzf and is skipped.
- `Snip.Fzf.Terminal.UnitLibrary/CLAUDE.md` does not yet describe `Screen/`: outside this task's touches (the two `Screen` folders).

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 136aeec8 e27f1845 87779ab5 3f985e1c.
- 2026-12-18: Doing -> Done. AnsiScreen replays fzf 0.76.0's bytes into primary and alternate ScreenFrames; SgrParser splits SGR text into styled runs
