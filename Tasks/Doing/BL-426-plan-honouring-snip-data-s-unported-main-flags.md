---
id: BL-426
title: Plan honouring snip data's unported main flags
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-176]
touches: [Tasks/Backlog]
requirement: none
created: 2026-12-18
completed:
---
# BL-426 — Plan honouring snip data's unported main flags

## Goal

Each main flag snip data accepts but does not honour has a filed port task.

## Context

BL-176's MillerUnportedOptions answers not yet ported (exit 2) for -I, --prepipe/--prepipex, --gzin/--bz2in/--zin/--zstdin, -S/-A, --ofmt (and MLR_OFMT), --load/--mload, --nr-progress-mod, -C, --no-auto-unsparsify, --errors-json and --time. Measure each with the pinned mlr 6.24.0 (mlr -I rewrites its input files: measure on copies), decide which library each belongs to (decompression is BCL System.IO.Compression; zstd and bz2 have no BCL support and need an ADR), and file one task per group.

## Acceptance criteria

- [ ] One Backlog task per group of flags exists, depending on this task, with non-overlapping touches.
- [ ] Each flag named in MillerUnportedOptions is covered by a filed task.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: fa18b6c7 74709ebf.
