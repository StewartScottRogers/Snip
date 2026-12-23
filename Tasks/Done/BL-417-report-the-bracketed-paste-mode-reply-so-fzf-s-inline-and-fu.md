---
id: BL-417
title: Report the bracketed paste mode reply so fzf's inline and full-screen exits restore ESC[?2004h
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-352]
touches: [Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Input/TerminalReplyParser.cs, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Model/FzfPasteModeReportEvent.cs, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Inline, Original/Fzf/Snip.Fzf.Terminal.UnitTests/Input, Original/Fzf/Snip.Fzf.Terminal.UnitTests/Inline, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Input/FzfInputDecoder.cs, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Input/ParsedInput.cs, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Model/FzfTerminalEvent.cs, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Fzf.md, Documentation/Planning/Decisions/ADR-0231-snip-fuzzy-restores-bracketed-paste-mode-as-reported-and-never-types-a-broken-report.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-417 — Report the bracketed paste mode reply so fzf's inline and full-screen exits restore ESC[?2004h

## Goal

When the terminal answers fzf's `ESC[?2004$p` with `ESC[?2004;1$y` or `;3$y` (paste mode already on), `FzfInlineScope.EndAsync` ends with `ESC[?2004h` instead of `ESC[?2004l`, as fzf 0.76.0's `disableModes` does.

## Context

Found in BL-352. fzf's `queryStartup` (`src/tui/light_unix.go`, MIT) reads the DECRPM reply into `pasteWasSet`; `disableModes` (`src/tui/light.go`) writes `ESC[?2004h` when it was 1 or 3, else `ESC[?2004l`. Snip's `TerminalReplyParser` (BL-349) drops the reply, so `FzfInlineScope` always ends with `ESC[?2004l`. Add an event for the reply (a new type in `Model/` is an addition, allowed by the project CLAUDE.md), have `CursorReportWait` keep it, and choose the closing mode from it. Measure with the pinned fzf under `script`, answering `ESC[4;1R ESC[?2004;1$y ESC[4;1R`.

## Acceptance criteria

- [x] A test in `Snip.Fzf.Terminal.UnitTests/Input` decodes `ESC[?2004;1$y`, `;2$y`, `;3$y`, `;4$y` and `;0$y` into the new event (or none for 0).
- [x] Tests in `Snip.Fzf.Terminal.UnitTests/Inline` pin `ESC[?2004h` at the end after a 1 or 3 reply, and `ESC[?2004l` after 2, 4, 0 or no reply, measured on fzf 0.76.0.
- [x] `Measure-CodeQuality.ps1 -Library Snip.Fzf.Terminal.UnitLibrary` passes every gate.

## Notes

- `touches` widened (no other task in Doing names these files): `FzfInputDecoder.cs` to bound a report that never ends, the documents that described the old behaviour, and ADR-0231.
- The first report counts, also a 0 (measured: `;0$y` then `;1$y` ends with `l`), so 0 is an event too.
- fzf types a broken or endless report into the query (measured); Snip drops it on purpose (ADR-0231).
- The goal covers `FzfInlineScope` only. The full-screen exit and pausing for a command are in `Snip.Fzf.Finder/Loop`, which BL-413 holds: BL-602. Terminal.app's exception: BL-603.

## Log

- 2026-12-18: Created from BL-352.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 15ae72e3 32ae6daa 89af00c1.
- 2026-12-22: Doing -> Done. An inline snip fuzzy leaves bracketed paste mode on when the terminal reported it on, as fzf 0.76.0 does, and a broken or endless report is dropped (ADR-0231); full screen is BL-602
