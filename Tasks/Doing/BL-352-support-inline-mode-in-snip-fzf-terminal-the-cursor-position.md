---
id: BL-352
title: Support inline mode in Snip.Fzf.Terminal: the cursor position request and --height
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-394, BL-349, BL-350, BL-351]
touches: [Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Inline, Original/Fzf/Snip.Fzf.Terminal.UnitTests/Inline]
requirement: none
created: 2026-12-18
completed:
---
# BL-352 — Support inline mode in Snip.Fzf.Terminal: the cursor position request and --height

## Goal

`FzfInlineScope` starts and ends fzf's non-fullscreen mode (`--height`): it asks the terminal for the cursor row, reserves lines below it by scrolling, and on exit clears them and leaves the cursor where fzf's would be.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). Measured in ADR-0161: fzf sends `ESC[6n` (cursor position) at start and waits for the answer with a timeout, then carries on. Translate the inline setup and teardown of `src/tui/light.go` (the `initialPosition`, scroll-to-make-room and restore paths) over `IFzfTerminal` and the decoder's cursor position event. Use a `TimeProvider`-based wait so tests run without sleeping. Cover: room available below the cursor, not enough room (scroll up), cursor on the last row, a terminal that never answers (the timeout), height given as lines, percent, `~` adaptive and negative forms (resolved by the size given by `FzfSizes`, BL-391, so take the resolved line count as a parameter here), and teardown clearing exactly the reserved lines.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Terminal.UnitTests/Inline` pin the bytes written and the final cursor position for each case above against `ScriptedTerminal`.
- [ ] A test replays `FzfInlineScope` output through `AnsiScreen` and checks the primary screen holds the earlier text, the reserved lines are blank during the run and blank again afterwards.
- [ ] `dotnet build Snip.Fzf.Terminal.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Terminal.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Terminal.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Threading.Tasks` and `TimeProvider` (inject it, no ambient clock); no console access in this task.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: feb5cd43 a1fed32c 3f985e1c.
