---
id: BL-1035
title: snip diff: -l, --no-dereference and --speed-large-files
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-1032]
touches: [Original/Diff, Conformance/Diff, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions, README.md]
requirement: none
created: 2026-12-30
completed: 2026-12-31
---
# BL-1035 — snip diff: -l, --no-dereference and --speed-large-files

## Goal

`snip diff` takes `-l`, `--no-dereference` and `--speed-large-files` (also `-H`) as GNU diff does.

## Context

Follows BL-1032 (ADR-0590, ADR-0593; never read diffutils source). `-l` starts `pr` and asks `SideEffectGate` first; on Windows the pinned diff writes MSYS link targets.

## Acceptance criteria

- [x] Differential tests match the pinned `diff` for each option ported, and what is not ends with exit code 2 saying so.

## Notes

- 2026-12-31: Stewart asked for it now. Done: `-l` and `--no-dereference` (ADR-0597). `--speed-large-files` (`-H`) stays refused with exit 2: it changes output and its rule is not reproduced (SCOPE.md, ADR-0597).
- Widened `touches` for the ADR, `KnownDifferences.txt` and README.md, which listed these options as missing.
- Differential tests: Windows 497 passed and 4 inconclusive or skipped; Linux (diff 3.12, GNU pr) 501 passed. macOS has no pinned diff.
- Found beyond the task: BL-1043 (a full disk ends with an unhandled exception, also without `-l`).
- `--help`, `-v` and `--version` moved to BL-1040 (BL-1036, 2026-12-31).

## Log

- 2026-12-30: Created.
- 2026-12-30: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-31: Deferred -> Backlog. Stewart asked for a deferred task; no Normal or High task is ready for Claude.
- 2026-12-31: Backlog -> Doing. Criteria at claim: c85313cc.
- 2026-12-31: Doing -> Done. snip diff takes -l and --no-dereference; --speed-large-files and -H stay refused (ADR-0597).
