---
id: BL-394
title: Add Snip.Fzf.Terminal: the terminal seam, the screen frame model and a scripted terminal
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Snip.slnx, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Snip.Fzf.Terminal.UnitLibrary.csproj, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Model, Original/Fzf/Snip.Fzf.Terminal.UnitTests/Snip.Fzf.Terminal.UnitTests.csproj, Original/Fzf/Snip.Fzf.Terminal.UnitTests/Model]
requirement: none
created: 2026-12-18
completed:
---
# BL-394 — Add Snip.Fzf.Terminal: the terminal seam, the screen frame model and a scripted terminal

## Goal

`Original/Fzf/Snip.Fzf.Terminal.UnitLibrary` and its `.UnitTests` twin exist and define what every other part of the finder builds on: `IFzfTerminal`, the key, mouse, resize and cursor-report event types, the `ScreenFrame` model, and `ScriptedTerminal`, a fake the units drive.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/tui/) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). Add the projects with `.claude/skills/new-project/SKILL.md` (register in `Snip.slnx`, a `CLAUDE.md` of at most 8,192 characters, no reference to another upstream). Define, one type per file under `Model/`: `IFzfTerminal` (size in columns and rows; asynchronous read of the next `FzfTerminalEvent` with cancellation; write of bytes; entering and leaving raw mode as one disposable scope; whether colours are supported and at what depth); `FzfTerminalEvent` and its cases (key with modifiers and the original bytes, mouse, resize, cursor position report, bracketed paste text); `FzfKey` covering every key name `FzfKeyNames` in Snip.Fzf.Options accepts (read that table, do not reference it: this library references nothing); `ScreenFrame` (a grid of `ScreenCell`: a grapheme, its display width 1 or 2, a `CellStyle` of foreground and background `TerminalColour` (default, ANSI 0-255, RGB) and attribute flags bold, dim, italic, underline, reverse, strikethrough) with value equality so tests compare frames; and `ScriptedTerminal`, which queues the events a test gives, records every write and its size, and can raise resize. ADR-0161 explains the split: everything above this seam is pure.

## Acceptance criteria

- [ ] The two projects are in `Snip.slnx`, build with `-warnaserror`, reference nothing but the BCL and have a CLAUDE.md under 8,192 characters.
- [ ] A unit test shows two `ScreenFrame`s with the same cells are equal and a changed style or a wide grapheme in one cell makes them differ.
- [ ] A unit test shows `ScriptedTerminal` returns queued events in order, records writes, and cancels a pending read.
- [ ] `dotnet build Snip.Fzf.Terminal.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Terminal.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Terminal.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Text.Rune`, `System.Globalization.StringInfo` (grapheme clusters), `System.Threading.Channels` for the event queue. Pure data and logic only in this task; nothing touches the console.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: e3c1252e 36f0d581 41a7334e 3f985e1c.
