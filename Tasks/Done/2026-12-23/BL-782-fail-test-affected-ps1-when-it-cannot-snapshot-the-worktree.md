---
id: BL-782
title: Fail Test-Affected.ps1 when it cannot snapshot the worktree
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [.claude/skills/parallel-lanes/Test-Affected.ps1]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-782 — Fail Test-Affected.ps1 when it cannot snapshot the worktree

## Goal

`Test-Affected.ps1` exits 3 when it cannot stage every changed file, instead of passing with no test run.

## Context

The script stages the worktree in a private index with `git add -A 2>$null` and never looks at the exit code. When git cannot read one file (one another process holds open, or a temporary file that vanishes while git runs), `git add -A` exits 128 and stages nothing, so the snapshot equals HEAD. Seen in BL-570: with eight changed C# files and nothing committed the script printed `Selected no test projects: the commits change no project`, `Build clean.` and exited 0; the same worktree a few minutes later selected 19 test projects. A `sed -i` on a task file was running at that moment, which is the likely cause but was not proved. That a locked file makes `git add -A` exit 128 with nothing staged was reproduced in a small repository.

## Acceptance criteria

- [x] With a changed C# file and a second new file held open without sharing, `Test-Affected.ps1 -Worktree <worktree> -ListOnly` exits 3 and prints git's error; with the file released it lists the affected test projects and exits 0.

## Notes

- Checked on Windows PowerShell 5.1 with a changed file of Snip.Fd.Output: with the second file locked, the old script selected no project and exited 0,
  the new one exits 3 with git's error; with it released, both list the same 6 test projects and exit 0. It tries three times, two seconds apart.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 5f9261d8.
- 2026-12-23: Doing -> Done. Test-Affected.ps1 exits 3 with git's error when a file cannot be staged, instead of passing with no test run.
