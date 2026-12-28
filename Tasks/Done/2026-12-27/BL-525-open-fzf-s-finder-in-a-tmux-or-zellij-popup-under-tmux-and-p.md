---
id: BL-525
title: Open fzf's finder in a tmux or Zellij popup under --tmux and --popup
priority: Low
assignee: Claude
pipeline: feature
depends-on: [BL-383]
touches: [Original/Fzf/Snip.Fzf.UnitLibrary/FzfFinderMode.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfFinderSystem.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfCommand.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfPopupRun.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfPopupPlan.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfPopupBecome.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfPopupMachine.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfPopupFiles.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfAiHelp.cs, Original/Fzf/Snip.Fzf.UnitLibrary/Snip.Fzf.UnitLibrary.csproj, Original/Fzf/Snip.Fzf.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.UnitTests/FzfPopupRunTests.cs, Documentation/Product/Upstreams/Fzf.md]
requirement: none
created: 2026-12-22
completed: 2026-12-27
---
# BL-525 — Open fzf's finder in a tmux or Zellij popup under --tmux and --popup

## Goal

Inside tmux or Zellij, `snip fuzzy --tmux` (or `--popup`) opens the finder in a popup, as fzf does.

## Context

fzf 0.76.0 opens a popup when `--tmux` or `--popup` is given, comes after any `--height`, and `TMUX` or `ZELLIJ` is set (`useTmux`, `useZellij` in `src/options.go`; `src/tmux.go`, `src/zellij.go`, MIT). Outside both it writes the same bytes with and without the option (measured, ADR-0161), as snip does. snip ignores the option inside them too. fzf runs itself again inside the popup and passes the streams through named pipes; `Snip.Fzf.Options` already types the position and size (`FzfPopup`).

## Acceptance criteria

- [x] Tests with a scripted process runner pin the popup command line, the exit code and the selection passed back, for tmux and for Zellij, each measured on the pinned fzf.
- [x] `--height` after `--tmux` draws in the current terminal.
- [x] `snip fuzzy --ai-help` no longer says that a popup is missing.
- [x] `Measure-CodeQuality.ps1 -Library Snip.Fzf.UnitLibrary` passes every gate.

## Notes

- `touches` widened: the popup needs seams in `FzfFinderSystem`, `--proxy-script` in `FzfCommand`, a SideEffects reference
  and the documents. No task in Doing named them.
- Design and the differences kept: ADR-0538 and three lines in `KnownDifferences.txt`.
- Measured with stand-ins for tmux and Zellij on fzf 0.76.0 (Linux container), then run with real tmux and Zellij:
  selection, exit codes, `become`, quoting, exported bash functions, endless input and HUP/TERM clean-up.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: f88778b4 2d403ddc 31a5a4d6 6e1d076c.
- 2026-12-27: Doing -> Done. snip fuzzy --tmux and --popup open the finder in a tmux or Zellij popup on Linux and macOS
