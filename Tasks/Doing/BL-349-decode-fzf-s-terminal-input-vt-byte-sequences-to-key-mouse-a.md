---
id: BL-349
title: Decode fzf's terminal input: VT byte sequences to key, mouse and paste events
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-394]
touches: [Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Input, Original/Fzf/Snip.Fzf.Terminal.UnitTests/Input]
requirement: none
created: 2026-12-18
completed:
---
# BL-349 — Decode fzf's terminal input: VT byte sequences to key, mouse and paste events

## Goal

`FzfInputDecoder` turns bytes read from a terminal in VT mode into `FzfTerminalEvent`s the way fzf's light renderer does, on every platform.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/tui/) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). Translate the input parser of fzf's light renderer (`src/tui/light.go`, its escape sequence tables) and its Windows counterpart's use of VT input (one decoder serves both, ADR-0161). Cover: UTF-8 characters split across reads; control characters (ctrl-a to ctrl-z, ctrl-space, ctrl-\\ ] ^ _); Esc alone after fzf's escape timeout (take the delay from fzf and pass it in so tests do not sleep); alt+character and alt+arrows; arrows, home, end, insert, delete, page keys and F1-F12 in both the `ESC [` and `ESC O` forms and with the `;2` to `;8` modifier suffixes (shift, ctrl, alt combinations); shift-tab; SGR mouse reports (`ESC [ < b ; x ; y M/m`: left, middle, right, wheel up and down, double click detection is the Actions part's); bracketed paste (`ESC [200~` ... `ESC [201~`); a cursor position report (`ESC [ row ; col R`). Unknown sequences are ignored without losing the next key, as fzf does. Measure borderline cases on the pinned fzf under a pseudo-terminal (ADR-0161) before pinning them.

## Acceptance criteria

- [ ] One test class per family in `Snip.Fzf.Terminal.UnitTests/Input` (characters, controls, escape and alt, navigation keys, function keys, modifiers, mouse, paste, cursor report) pins every sequence above, including a sequence split across two reads and an unknown sequence followed by a valid key.
- [ ] Every key name in the `FzfKey` enumeration is reachable from at least one byte sequence or is documented in the type as never produced by a terminal.
- [ ] `dotnet build Snip.Fzf.Terminal.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Terminal.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Terminal.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Text.Rune`, `System.Globalization.StringInfo` (grapheme clusters), `System.Threading.Channels` for the event queue. Pure data and logic only in this task; nothing touches the console.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 2cfaf692 0c23d06f 3f985e1c.
