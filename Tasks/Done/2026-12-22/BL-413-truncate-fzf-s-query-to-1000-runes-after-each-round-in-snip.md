---
id: BL-413
title: Truncate fzf's query to 1000 runes after each round in Snip.Fzf.Finder
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-378, BL-371]
touches: [Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Keymap/FzfActionDispatcher.cs, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Keymap/IFzfDispatchState.cs, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Actions.UnitTests/Keymap]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-413 — Truncate fzf's query to 1000 runes after each round in Snip.Fzf.Finder

## Goal

After every round of actions the finder cuts the query to its first 1,000 runes and keeps the cursor within it, as fzf 0.76.0's `truncateQuery` does.

## Context

fzf 0.76.0 (MIT) calls `t.truncateQuery()` in its event loop after each key's action list (`src/terminal.go`, `maxPatternLength = 1000` in `src/constants.go`), not inside each action: `put(<1,001 runes>)+backward-delete-char` keeps 1,000 runes. The editing actions of BL-371 (`Snip.Fzf.Actions` `Editing/`, over `FzfQueryEditor`) do not truncate, so the finder's loop (BL-378) must, between the dispatcher's round and the `change` comparison. Measure on the pinned fzf 0.76.0 under `script` in WSL before pinning (`put` of 1,001 characters, then `--print-query`).

## Acceptance criteria

- [x] A test in `Snip.Fzf.Finder.UnitTests/Loop` pins that a round leaving 1,001 runes leaves the first 1,000, with the cursor clamped, measured on the pinned fzf 0.76.0 (command and date in a comment).
- [x] `dotnet test Snip.Fzf.Finder.UnitTests --filter TestCategory!=Integration` is green and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Finder.UnitLibrary` passes every gate.

## Notes

Found by BL-371.

- `touches` widened to the dispatcher and its state interface: the `change` comparison is inside `FzfActionDispatcher`, so the cut needs a call there. No task in Doing names those files.
- Measured on the pinned fzf 0.76.0 (Linux container, `script`, 2026-12-22): a round that accepts prints the cut query too; `--query` is cut by the first round, not at the start; a hidden input and an `--expect` key leave it whole; a paste is cut after each character; `search(...)` in the same round keeps its text.
- What `change` adds itself stays until the next round.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 7bddcf40 e5ca9e78.
- 2026-12-22: Doing -> Done. snip fuzzy cuts the query to 1,000 runes after each round and pasted character and before an action's exit, as fzf 0.76.0
