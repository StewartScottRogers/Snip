---
id: BL-1036
title: Write snip diff's scope: what of GNU diff it takes and what it leaves out
priority: Normal
assignee: Claude
pipeline: docs
depends-on: []
touches: [Original/Diff/SCOPE.md]
requirement: none
created: 2026-12-31
completed:
---
# BL-1036 — Write snip diff's scope: what of GNU diff it takes and what it leaves out

## Goal

`Original/Diff/SCOPE.md` says what of GNU diff 3.12 `snip diff` takes, and each thing it leaves out with why.

## Context

Stage 'scope' of CLAUDE.md, 'New commands go one at a time'. Snippy asks in particular which of BL-1035's options
(`-l`, `--no-dereference`, `--speed-large-files`, `--help`, `--version`) are in or out. Work from GNU's manual and the
binary's behaviour, never its source (ADR-0590). ADR-0590 to ADR-0595 and `KnownDifferences.txt` hold the deliberate differences.

## Acceptance criteria

- [ ] Every option in GNU diff 3.12's `--help` output is listed as taken or left out, and each left out has its reason.
- [ ] Each option of BL-1035 is marked in or out; an option marked in has a task, and BL-1035 says what stays deferred.
- [ ] Every `diff` line of `KnownDifferences.txt` is named or linked.

## Notes

## Log

- 2026-12-31: Created.
- 2026-12-31: Backlog -> Doing. Criteria at claim: daf98a3b 9c1af809 246763e2.
