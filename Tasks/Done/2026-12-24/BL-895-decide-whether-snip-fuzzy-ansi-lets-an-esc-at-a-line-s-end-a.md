---
id: BL-895
title: Decide whether snip fuzzy --ansi lets an ESC at a line's end and C1 controls reach the terminal as fzf does
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Filter.UnitLibrary, Original/Fzf/Snip.Fzf.Filter.UnitTests]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-895 — Decide whether snip fuzzy --ansi lets an ESC at a line's end and C1 controls reach the terminal as fzf does

## Goal

It is decided and recorded whether `snip fuzzy --ansi` stays as open as fzf 0.76.0 to escape sequences that a line can still send to the terminal, and the code does what was decided.

## Context

Found by BL-714. `--ansi` takes the escape sequences out of a line, but fzf leaves these, and snip prints the same bytes:

- An ESC at the end of a line. `--accept-nth` can then join it to another field: the line `]0;title BEL x ESC` (blank only between BEL and `x`) with `--accept-nth=2,1` or `--accept-nth={2}{1}` prints `x ESC ]0;title BEL`, a live title command.
- With `--read0`, an ESC before a line feed.
- C1 controls: U+009B starts a control sequence on a terminal that honours C1 controls.
- BEL and other control characters outside a sequence, as in `ESC ]0; BEL`, of which only `ESC ]` is taken out.

Without `--ansi` the filter prints every line as it was read. ADR-0002 asks for the upstream's bytes, so being stricter is a deliberate difference and needs its own ADR. BL-732, BL-735 and BL-797 ask the same question of other commands: read any decision made there first, and give the same answer unless there is a reason not to.

## Acceptance criteria

- [x] BL-732 holds this task's work and criteria.

## Notes

Merged into BL-732 by BL-928, because one cause is one task (ADR-0395). Nothing was built here.

The criteria before that, none of them ticked:

- An ADR records the decision for each case above, with its reason and how it fits with BL-732, BL-735 and BL-797.
- Unit tests in `Snip.Fzf.Filter.UnitTests` pin what is printed for each case.
- `Measure-CodeQuality.ps1 -Library Snip.Fzf.Filter.UnitLibrary` passes every gate.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: f6c59e68.
- 2026-12-24: Doing -> Done. Not built: merged into BL-732 (ADR-0395, BL-928).
