---
id: BL-376
title: Port fzf's mouse handling in Snip.Fzf.Actions: click, double click, wheel and header clicks
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-369, BL-349, BL-364]
touches: [Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Mouse, Original/Fzf/Snip.Fzf.Actions.UnitTests/Mouse]
requirement: none
created: 2026-12-18
completed:
---
# BL-376 — Port fzf's mouse handling in Snip.Fzf.Actions: click, double click, wheel and header clicks

## Goal

Mouse events map to the cursor, marks, preview scrolling and `click-header`/`click-footer` events as fzf does, and are off under `--no-mouse`.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/terminal.go) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); the authoritative action list is the table in Snip.Fzf.Options' `FzfBindingChecks` and `fzf --man` "AVAILABLE ACTIONS" at 0.76.0. Each action is one file in the group's folder, found through the group's `IFzfActionGroup` class (BL-369); the group defines its own service interfaces in its folder, which the Finder implements. Translate fzf's mouse handling in `src/terminal.go` (`handleMouse`): left click on a list row moves the cursor, ctrl-click toggles, double click accepts (the double-click interval and its comparison with an injected `TimeProvider`), right click, wheel in the list and in the preview, a click in the input moving the text cursor, clicks on the header lines and footer raising the `click-header`/`click-footer` events with the clicked text for `$FZF_CLICK_HEADER_*`, and the `--scroll-off` effect. It takes rectangles from `FzfScreenLayout` (BL-364) and events from the input decoder (BL-349).

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Actions.UnitTests/Mouse` pin each event over a scripted layout, double click inside and outside the interval, and `--no-mouse` ignoring all.
- [ ] `dotnet build Snip.Fzf.Actions.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Actions.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Actions.UnitLibrary` passes every gate.

## Notes

BCL survey: no I/O in this task; child processes only through `IFzfProcessRunner` (BL-357) and `FzfPlaceholderExpander` (BL-358) where an action runs a command.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: fb9f5f09 0f01df1d.
