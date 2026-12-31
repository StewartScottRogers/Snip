---
id: BL-1032
title: snip diff: add the context format, -B and the rest of GNU diff's options
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-1030]
touches: [Original/Diff, Conformance/Diff]
requirement: none
created: 2026-12-30
completed:
---
# BL-1032 — snip diff: add the context format, -B and the rest of GNU diff's options

## Goal

`snip diff` takes the options of GNU diff that BL-1030 left out, or ends with exit code 2 saying so.

## Context

Follows BL-1030 (ADR-0590, ADR-0592; never read diffutils source). Left: `-c`/`-C` first, then `-B`, `-I`, `-y`, `-p`/`-F`, `-e`, `-n`, `-d`, `-S`, `-t`, `-T`, `--no-dereference` (on Windows diff writes MSYS link targets), `--ignore-file-name-case`, `--from-file`, `--to-file`, `--color` and the format strings. `-l` starts a program and must ask `SideEffectGate`. Split if too big.

## Acceptance criteria

- [ ] Differential tests match the pinned `diff` for each option added.
- [ ] What is not ported ends with exit code 2 and says so.
- [ ] The quality gates and fast tests pass.

## Notes

## Log

- 2026-12-30: Created.
- 2026-12-30: Backlog -> Doing. Criteria at claim: c6a286b7 a37f264a 792bd323.
