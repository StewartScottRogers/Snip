---
id: BL-638
title: Skip fzf's paste mode query in Apple's Terminal.app, which prints its last letter over the text
priority: Low
assignee: Claude
pipeline: feature
depends-on: [BL-637]
touches: [Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Inline, Original/Fzf/Snip.Fzf.Terminal.UnitTests/Inline, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop]
requirement: none
created: 2026-12-22
completed:
---
# BL-638 — Skip fzf's paste mode query in Apple's Terminal.app, which prints its last letter over the text

## Goal

With `TERM_PROGRAM=Apple_Terminal`, `snip fuzzy` sends one `ESC[6n` at startup and no `ESC[?2004$p`, as fzf 0.76.0 does.

## Context

Found in BL-417 by reading fzf's `queryStartup` (`src/tui/light_unix.go`, MIT); not measured. Terminal.app prints the `p` of the query over existing text instead of answering, and rubbing it out leaves the character blank. `FzfInlineScope.StartAsync` always sends all three queries.

## Acceptance criteria

- [ ] A test in `Snip.Fzf.Terminal.UnitTests/Inline` pins the startup bytes with and without `TERM_PROGRAM=Apple_Terminal`, measured on fzf 0.76.0.
- [ ] `Measure-CodeQuality.ps1 -Library Snip.Fzf.Terminal.UnitLibrary,Snip.Fzf.Finder.UnitLibrary` passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: a28662be 529dfe10.
