---
id: BL-637
title: Ask for bracketed paste mode in fzf's full-screen finder and restore it on exit and before commands
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-417, BL-413]
touches: [Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderScreen.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Inline, Original/Fzf/Snip.Fzf.Terminal.UnitTests/Inline, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderPart.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderStart.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Signals/FzfSignalPart.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Signals/FzfSignalPartTests.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Fzf.md, Original/Fzf/Snip.Fzf.UnitTests/ScriptedFinderSystem.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-637 — Ask for bracketed paste mode in fzf's full-screen finder and restore it on exit and before commands

## Goal

When the terminal says at startup that bracketed paste mode is on, `snip fuzzy` leaves it on (`ESC[?2004h`) after a full-screen finder ends and whenever a command gets the terminal, as fzf 0.76.0 does.

## Context

Found in BL-417, which did this for the end of an inline finder: `FzfInlineScope.WasPasteModeOn` says what the terminal reported. fzf (`src/tui/light.go`, MIT) sends its startup queries `ESC[6n ESC[?2004$p ESC[6n` in full screen too, right after entering the alternate screen, and `disableModes` runs in both `Close` and `Pause`. Snip's `FzfFinderScreen` sends no query in full screen, and its `ModesOff` always writes `ESC[?2004l`. Measured on fzf 0.76.0 on Linux: a full-screen finder answered `ESC[4;1R ESC[?2004;1$y ESC[4;1R` ends with `ESC[?2004h`; answered `;2$y` or nothing, with `ESC[?2004l`. ADR-0231 holds what Snip does with broken answers and on Windows.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Finder.UnitTests/Loop` pin that a full-screen finder sends the startup queries once, and ends with `ESC[?2004h` after a 1 or 3 report and `ESC[?2004l` after 0, 2, 4 or none, measured on fzf 0.76.0.
- [x] Tests in `Snip.Fzf.Finder.UnitTests/Loop` pin that pausing for a command writes `ESC[?2004h` after a 1 or 3 report, inline and in full screen, measured on fzf 0.76.0.
- [x] A key typed while the full-screen finder waits for the answers reaches the query.
- [x] `Measure-CodeQuality.ps1 -Library Snip.Fzf.Finder.UnitLibrary,Snip.Fzf.Terminal.UnitLibrary` passes every gate.

## Notes

- `touches` widened (no other task in Doing names these files): the signals were watched only once the finder was shown, so one that came
  during the new startup wait would have ended the process with the terminal in raw mode on the alternate screen. fzf ends with 130
  after the wait, all restored (measured), and so does Snip now, inline too. The documents described the old behaviour.
- `FzfStartupQuery` holds the queries, the wait and the rub-out that were in `FzfInlineScope`; both screens use it. ADR-0231 covers the
  rest, so there is no new ADR.
- An inline start cancelled through the API while the area's top row is asked left the mouse and paste modes on; it now restores them.
- Measured side by side with fzf 0.76.0 on a Linux pseudo-terminal, 2026-12-23: reports 0 to 4 and none, `execute`, keys typed during
  the wait, and SIGTERM, SIGHUP and SIGINT during the wait gave the same modes, query and exit code.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: dcb86941 215e97de 66167ec5 fe6feac1.
- 2026-12-23: Doing -> Done. A full-screen snip fuzzy asks the terminal at startup and, with an inline one, leaves bracketed paste mode as reported on exit and for commands, as fzf 0.76.0 does
