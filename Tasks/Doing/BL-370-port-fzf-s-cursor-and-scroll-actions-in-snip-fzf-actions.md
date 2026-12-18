---
id: BL-370
title: Port fzf's cursor and scroll actions in Snip.Fzf.Actions
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-369]
touches: [Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Movement, Original/Fzf/Snip.Fzf.Actions.UnitTests/Movement]
requirement: none
created: 2026-12-18
completed:
---
# BL-370 — Port fzf's cursor and scroll actions in Snip.Fzf.Actions

## Goal

The cursor, scroll and jump actions of fzf 0.76.0 behave as fzf's: each a file in `Movement/` plus one `IFzfActionGroup` class (BL-369) that registers them.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/terminal.go, `parseKeymap`, `defaultKeymap`, the `actionType` list) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); measure unclear actions on a pseudo-terminal (ADR-0161). The authoritative action list is the table in Snip.Fzf.Options' `FzfBindingChecks` and `fzf --man` "AVAILABLE ACTIONS" at 0.76.0. Actions: `up`, `down`, `up-match`, `down-match`, `prev-selected`, `next-selected`, `page-up`, `page-down`, `half-page-up`, `half-page-down`, `first`, `last`, `top`, `pos(N)` (negative from the end), `offset-up`, `offset-down`, `offset-middle`, `scroll-up`... (every movement action in the table), `jump`, `jump-accept` with `--jump-labels`, and `--cycle` wrapping and `--scroll-off`, `--layout=reverse`'s inverted meaning of up and down (measured). They work on `FzfSelection` and a page-size service defined in `Movement/`.

## Acceptance criteria

- [ ] One test class per action family in `Snip.Fzf.Actions.UnitTests/Movement` pins the resulting cursor and scroll offset from a scripted list for each action above, with `--cycle`, `--layout=reverse`, an empty list and a one-item list; two behaviours are checked against the pinned fzf on a pseudo-terminal (note command and date).
- [ ] `dotnet build Snip.Fzf.Actions.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Actions.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Actions.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Collections.Frozen` / `Dictionary` for the registry; no I/O. Each action is its own file in the group's folder and is covered by its group's `IFzfActionGroup` class found by reflection, so tasks for other groups never edit the same file (root CLAUDE.md, "Parallelism").

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 4d7db2e3 0f01df1d.
