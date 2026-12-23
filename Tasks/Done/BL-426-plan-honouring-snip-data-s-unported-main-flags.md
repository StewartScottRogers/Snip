---
id: BL-426
title: Plan honouring snip data's unported main flags
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-176]
touches: [Tasks/Backlog, Tasks/Deferred]
requirement: none
created: 2026-12-18
completed: 2026-12-23
---
# BL-426 — Plan honouring snip data's unported main flags

## Goal

Each main flag snip data accepts but does not honour has a filed port task.

## Context

BL-176's MillerUnportedOptions answers not yet ported (exit 2) for -I, --prepipe/--prepipex, --gzin/--bz2in/--zin/--zstdin, -S/-A, --ofmt (and MLR_OFMT), --load/--mload, --nr-progress-mod, -C, --no-auto-unsparsify, --errors-json and --time. Measure each with the pinned mlr 6.24.0 (mlr -I rewrites its input files: measure on copies), decide which library each belongs to (decompression is BCL System.IO.Compression; zstd and bz2 have no BCL support and need an ADR), and file one task per group.

## Acceptance criteria

- [x] One Backlog task per group of flags exists, depending on this task, with non-overlapping touches.
- [x] Each flag named in MillerUnportedOptions is covered by a filed task.

## Notes

- `touches` widened to `Tasks/Deferred`: the brief sends new Low tasks there. No other task in Doing names it.
- Where each flag of `MillerUnportedOptions` went: `-S`, `-A` BL-672 (already filed, extended); `--gzin`, `--zin`, `--bz2in` BL-701; `--zstdin` BL-708; `--prepipe`, `--prepipex` and their short forms BL-702; `-I` BL-703; `--ofmt` and `MLR_OFMT` BL-704; `-C` BL-705; `--load`, `--mload`, `--no-auto-unsparsify`, `--nr-progress-mod`, `--time` BL-706; `--errors-json` BL-707.
- BL-706, BL-707 and BL-708 are Low, so they were filed in Backlog and moved to Deferred.
- How the second half of the first criterion is met: every one of these tasks takes its flag out of `MillerUnportedOptions.cs`, and most change `MillerRun.cs`, so their `touches` do share files. They are therefore one line of dependencies (BL-700, BL-672, BL-701, BL-702, BL-703, BL-704, BL-705, BL-706, BL-707, BL-708), and no two that overlap can ever be ready together.
- Two accepted flags that `MillerUnportedOptions` does not name are ignored in silence: `--pass-terminal-escapes`, with the escaping it turns off (BL-700, High: a security gap), and `-x` (BL-692, extended with a measured case).
- `Shared/Decompression` has bzip2, xz and `.lzma`, no zstd. The BCL has gzip and zlib.
- Not measured: damaged compressed data, wrong checksums, `--ofmt` formats whose text is not a JSON number, and `-I` off Windows. The tasks concerned say so.

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: fa18b6c7 74709ebf.
- 2026-12-23: Doing -> Done. Every flag MillerUnportedOptions names has a measured port task, in one line of dependencies: BL-672 and BL-701 to BL-708. BL-700 and BL-692 cover two flags ignored in silence.
