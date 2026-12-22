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
completed: 2026-12-18
---
# BL-370 — Port fzf's cursor and scroll actions in Snip.Fzf.Actions

## Goal

The cursor, scroll and jump actions of fzf 0.76.0 behave as fzf's: each a file in `Movement/` plus one `IFzfActionGroup` class (BL-369) that registers them.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/terminal.go, `parseKeymap`, `defaultKeymap`, the `actionType` list) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); measure unclear actions on a pseudo-terminal (ADR-0161). The authoritative action list is the table in Snip.Fzf.Options' `FzfBindingChecks` and `fzf --man` "AVAILABLE ACTIONS" at 0.76.0. Actions: `up`, `down`, `up-match`, `down-match`, `prev-selected`, `next-selected`, `page-up`, `page-down`, `half-page-up`, `half-page-down`, `first`, `last`, `top`, `pos(N)` (negative from the end), `offset-up`, `offset-down`, `offset-middle`, `scroll-up`... (every movement action in the table), `jump`, `jump-accept` with `--jump-labels`, and `--cycle` wrapping and `--scroll-off`, `--layout=reverse`'s inverted meaning of up and down (measured). They work on `FzfSelection` and a page-size service defined in `Movement/`.

## Acceptance criteria

- [x] One test class per action family in `Snip.Fzf.Actions.UnitTests/Movement` pins the resulting cursor and scroll offset from a scripted list for each action above, with `--cycle`, `--layout=reverse`, an empty list and a one-item list; two behaviours are checked against the pinned fzf on a pseudo-terminal (note command and date).
- [x] `dotnet build Snip.Fzf.Actions.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Actions.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Actions.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Collections.Frozen` / `Dictionary` for the registry; no I/O. Each action is its own file in the group's folder and is covered by its group's `IFzfActionGroup` class found by reflection, so tasks for other groups never edit the same file (root CLAUDE.md, "Parallelism").

Delivered (2026-12-18): `Movement/FzfMovementActions` registers 22 names (`up`, `down`, `up-match`, `down-match`, `first`/`top`, `best`, `last`, `pos`, `page-up`, `page-down`, `half-page-up`, `half-page-down`, `offset-up`, `offset-down`, `offset-middle`, `prev-selected`/`up-selected`, `next-selected`/`down-selected`, `jump`, `jump-accept`). fzf 0.76.0 has no `scroll-up` list action (only `preview-*`, which are BL-374's). Services the finder provides through `FzfActionContext`: `FzfSelection`, `FzfMovementSettings` (`--cycle`, `--layout`, `--scroll-off`, `--jump-labels`), `IFzfListViewport` (page size `MaxItems`, scroll `Offset`, `--gap`, multi-line measure), `IFzfRawList` (`--raw` matches, for `up-match`/`down-match`/`best`) and `FzfJumpState` (jump mode; `Land` handles the key typed after `jump`, which the finder's loop calls and which raises `jump`/`jump-cancel`). `FzfListConstraint.Apply` is fzf's `constrain` (scroll-off, multi-line fill); the renderer calls it before drawing, as `printList` does.

Measured on fzf 0.76.0 under `script` in WSL, 2026-12-18 (`stty rows 10 cols 40; seq 20 | fzf --bind u:up,d:down,P:page-up,...` with keys sent 0.15 s apart, Enter's output read for the cursor, `jump-accept` then label `a` for the entry at the scroll offset; `-m` cases read with `clear-selection+accept`): about 100 cases, every one pinned in the Movement tests, including `--gap` 1/2/3/9 for the multi-line page and scroll paths. Notable: the offset reveals that `offset-up` with the default scroll-off moves the cursor and holds the offset until the cursor is 3 lines in (5 x `offset-up`: cursor `6`, offset at `3`); `pos(x)` does nothing; `pos(0)` is the first entry.

Not done here (outside `touches`): the Actions project's CLAUDE.md does not yet describe the Movement services; the finder must provide them and call `FzfJumpState.Land` in jump mode.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 4d7db2e3 0f01df1d.
- 2026-12-18: Doing -> Done. 22 movement actions registered in Movement/, every measured fzf 0.76.0 case pinned, gates at 100%.
