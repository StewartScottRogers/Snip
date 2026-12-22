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
completed: 2026-12-18
---
# BL-349 — Decode fzf's terminal input: VT byte sequences to key, mouse and paste events

## Goal

`FzfInputDecoder` turns bytes read from a terminal in VT mode into `FzfTerminalEvent`s the way fzf's light renderer does, on every platform.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/tui/) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). Translate the input parser of fzf's light renderer (`src/tui/light.go`, its escape sequence tables) and its Windows counterpart's use of VT input (one decoder serves both, ADR-0161). Cover: UTF-8 characters split across reads; control characters (ctrl-a to ctrl-z, ctrl-space, ctrl-\\ ] ^ _); Esc alone after fzf's escape timeout (take the delay from fzf and pass it in so tests do not sleep); alt+character and alt+arrows; arrows, home, end, insert, delete, page keys and F1-F12 in both the `ESC [` and `ESC O` forms and with the `;2` to `;8` modifier suffixes (shift, ctrl, alt combinations); shift-tab; SGR mouse reports (`ESC [ < b ; x ; y M/m`: left, middle, right, wheel up and down, double click detection is the Actions part's); bracketed paste (`ESC [200~` ... `ESC [201~`); a cursor position report (`ESC [ row ; col R`). Unknown sequences are ignored without losing the next key, as fzf does. Measure borderline cases on the pinned fzf under a pseudo-terminal (ADR-0161) before pinning them.

## Acceptance criteria

- [x] One test class per family in `Snip.Fzf.Terminal.UnitTests/Input` (characters, controls, escape and alt, navigation keys, function keys, modifiers, mouse, paste, cursor report) pins every sequence above, including a sequence split across two reads and an unknown sequence followed by a valid key.
- [x] Every key name in the `FzfKey` enumeration is reachable from at least one byte sequence or is documented in the type as never produced by a terminal.
- [x] `dotnet build Snip.Fzf.Terminal.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Terminal.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Terminal.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Text.Rune`, `System.Globalization.StringInfo` (grapheme clusters), `System.Threading.Channels` for the event queue. Pure data and logic only in this task; nothing touches the console.

Delivered (2026-12-18): `Snip.Fzf.Terminal.Input.FzfInputDecoder` (`Decode(bytes)`, `DecodeExpired()`, `TimeUntilExpiry`, `EscapeDelay`, `EscapeDelayFrom(ESCDELAY)`, default 100 ms) translates fzf 0.76.0's `GetChar`, `escSequence`, `parseEscSequence`, `mouseSequence`, `csiEnd`, `stringEnd`, `stringReply`, `incompleteEscape` and `stillArriving` (`src/tui/light.go`, fetched at tag v0.76.0) into `CharacterParser`, `EscapeSequenceParser`, `CsiKeyParser`, `MouseReportParser`, `TerminalReplyParser`, `InputFraming`, `KeyModifierParameters` and `KeyOfCharacter`. Timing follows fzf's read loop on the injected `TimeProvider`: a lone Escape (or a partial UTF-8 character) waits `EscapeDelay` from the last read; a CSI/SS3 without its final byte waits max(delay, 100 ms) and then, as fzf's second chance, waits for the next read without limit and drops only its own bytes if still unknown.

Measured on fzf 0.76.0 (Linux release under `script` in WSL, every key bound to `execute-silent(echo $FZF_KEY >> log)`): \e then a 30 ms later = alt-a, 400 ms later = esc then a; \e\e = esc; \e\e[A = alt-up; \e\e[H = home; \e\r = ctrl-alt-m; \e\b = ctrl-alt-backspace; \e\177 = alt-backspace; \e space = alt-space; \377 = esc; \e[ or \eO then q 400 ms later = alt-[ / alt-O then q; ctrl codes 1..31 and 127 as `KeyOfCharacter`; SS3/CSI arrows, home/end, insert/delete/pages, rxvt \e[7$ = home, F1-F12; modifiers ;2..;9 and ;10..;16 for arrows/home/end/delete/pages; \eO1;5A = ctrl-up; \e[1; split 50 or 400 ms before 5A = ctrl-up; \e[99~a, \e[1;5Pa (ctrl-f1), \e[15;5~a (ctrl-f5), \e[2$ and \e[3^ are dropped keeping a; \e[12;34Ra and \e[1;5Ra are taken as cursor reports; paste \e[200~ab\e[201~c types abc and a pasted \n fires ctrl-j.

Decisions (Claude under Stewart's delegation, within the BL-394 model): (1) fzf returns Escape for a UTF-8 character split across two reads 50 ms apart (measured: esc esc); Snip joins the pieces when the rest comes within the escape delay, as the task asks, and gives fzf's Escape-per-byte after it. (2) Bracketed paste is one `FzfPasteEvent` with the text between the brackets (invalid UTF-8 as U+FFFD); fzf feeds those bytes as ordinary keys (a pasted newline is ctrl-j), so the Actions part replays `Text` through a decoder to match. (3) A cursor report becomes `FzfCursorPositionEvent` (fzf consumes it silently); a report with row or column 0 or too large is dropped. (4) Mouse reports are always decoded (`--no-mouse` is the finder's to ignore); a report with a row below 1 is dropped; `IsDoubleClick` is always false (the Actions part keeps the clock); horizontal wheel codes 66/67 give `FzfMouseButton.None`. (5) Alt-enter arrives as Character m with Ctrl|Alt and ctrl-h as Backspace with Ctrl, as fzf's renderer reads them; the keymap maps fzf's names onto those (BL-392's equivalences). Every `FzfKey` value is produced (KeyReachabilityTests). No ADR or project CLAUDE.md change: both lie outside this task's `touches`; the decisions are recorded here and in the types' XML documentation.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 2cfaf692 0c23d06f 3f985e1c.
- 2026-12-18: Delivered. eleven Input test classes added; Snip.Fzf.Terminal.UnitTests 530 tests green; build -warnaserror clean; Measure-CodeQuality -Library Snip.Fzf.Terminal.UnitLibrary 100% line and branch, 0 failing members (worst CRAP 10).
- 2026-12-18: Doing -> Done. FzfInputDecoder turns VT input bytes into fzf 0.76.0's key, mouse, paste and cursor report events, with split reads and the escape delay on an injected TimeProvider
