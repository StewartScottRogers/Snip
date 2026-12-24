---
id: BL-735
title: Decide which escape sequences mlr lets through snip data should stop at a terminal
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-709]
touches: [Documentation/Planning/Decisions]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-735 — Decide which escape sequences mlr lets through snip data should stop at a terminal

## Goal

An ADR says, for each way below that a hostile file can still reach the terminal through `snip data`, whether snip stays with mlr or differs, and a task is filed for each difference chosen.

## Context

Found in BL-709, which matches mlr 6.24.0. Measured at a pseudo-terminal, mlr and snip both send these unchanged:

- C1 controls written as UTF-8 (U+009B is CSI, U+009D is OSC) in names and values of every format. Some terminals obey them.
- Every control character in NIDX values.
- `print`, `printn`, `eprint`, `eprintn`, and `tee`, `emit` and `print` redirected to stdout or stderr. A program may print colours on purpose, so these are the weakest case for differing. `dump` escapes C0 controls as JSON and sends DEL and C1.
- Comments passed by `--pass-comments`.
- Error messages on standard error that quote data or arguments: the file name in `mlr: open <name>: no such file or directory`, the names in `mlr: CSV schema change`, a verb or option not found, `mlr histogram: cannot parse`.

BL-709's advice: differ for C1, NIDX and error messages, at a terminal only; stay with mlr for `print` and redirects. ADR-0002 asks for upstream's bytes, so a difference needs an ADR and a line in `KnownDifferences.txt`. A raw C1 byte is not at risk today, because snip reads it as U+FFFD; BL-640 would change that.

## Acceptance criteria

- [x] BL-732 holds this task's work and criteria.

## Notes

Merged into BL-732 by BL-928, because one cause is one task (ADR-0395). Nothing was built here.

The criteria before that, none of them ticked:

- An ADR decides each item above, with its reason.
- A task exists for each difference the ADR chooses.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: f6c59e68.
- 2026-12-24: Doing -> Done. Not built: merged into BL-732 (ADR-0395, BL-928).
