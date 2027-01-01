---
id: BL-1036
title: Write snip diff's scope: what of GNU diff it takes and what it leaves out
priority: Normal
assignee: Claude
pipeline: docs
depends-on: []
touches: [Original/Diff/SCOPE.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Tasks/Deferred/BL-1035-snip-diff-l-no-dereference-speed-large-files-help-and-versio.md, Tasks/Backlog/BL-1038-audit-snip-diff-by-agents-that-built-none-of-it-and-fix-or-f.md]
requirement: none
created: 2026-12-31
completed: 2026-12-31
---
# BL-1036 — Write snip diff's scope: what of GNU diff it takes and what it leaves out

## Goal

`Original/Diff/SCOPE.md` says what of GNU diff 3.12 `snip diff` takes, and each thing it leaves out with why.

## Context

Stage 'scope' of CLAUDE.md, 'New commands go one at a time'. Snippy asks in particular which of BL-1035's options
(`-l`, `--no-dereference`, `--speed-large-files`, `--help`, `--version`) are in or out. Work from GNU's manual and the
binary's behaviour, never its source (ADR-0590). ADR-0590 to ADR-0595 and `KnownDifferences.txt` hold the deliberate differences.

## Acceptance criteria

- [x] Every option in GNU diff 3.12's `--help` output is listed as taken or left out, and each left out has its reason.
- [x] Each option of BL-1035 is marked in or out; an option marked in has a task, and BL-1035 says what stays deferred.
- [x] Every `diff` line of `KnownDifferences.txt` is named or linked.

## Notes

- `touches` widened: the KnownDifferences line for `-h`, `--inhibit-hunk-merge` and `--sdiff-merge-assist` (ADR-0395), what stays in BL-1035, and BL-1038 now waiting on BL-1040. No other task was in Doing.
- `--help`, `-v` and `--version` are marked to be taken (BL-1040, filed): a refusal tells the user to try `diff --help`, which is refused. `-l`, `--no-dereference` and `--speed-large-files` stay in BL-1035.

## Log

- 2026-12-31: Created.
- 2026-12-31: Backlog -> Doing. Criteria at claim: daf98a3b 9c1af809 246763e2.
- 2026-12-31: Doing -> Done. Original/Diff/SCOPE.md says what snip diff takes of GNU diff 3.12 and why the rest is not taken
