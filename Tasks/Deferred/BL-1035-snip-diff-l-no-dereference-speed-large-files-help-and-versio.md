---
id: BL-1035
title: snip diff: -l, --no-dereference, --speed-large-files, --help and --version
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-1032]
touches: [Original/Diff, Conformance/Diff]
requirement: none
created: 2026-12-30
completed:
---
# BL-1035 — snip diff: -l, --no-dereference, --speed-large-files, --help and --version

## Goal

`snip diff` takes `-l`, `--no-dereference`, `--speed-large-files`, `--help` and `--version` as GNU diff does.

## Context

Follows BL-1032 (ADR-0590, ADR-0593; never read diffutils source). `-l` starts `pr` and asks `SideEffectGate` first; on Windows the pinned diff writes MSYS link targets.

## Acceptance criteria

- [ ] Differential tests match the pinned `diff` for each option ported, and what is not ends with exit code 2 saying so.

## Notes

## Log

- 2026-12-30: Created.
- 2026-12-30: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
