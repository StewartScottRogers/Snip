---
id: BL-493
title: Report a walked file named like a Windows device as rg does in snip search
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-066]
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary/Searching/FileSearcher.cs, Original/Ripgrep/Snip.Ripgrep.UnitTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-493 — Report a walked file named like a Windows device as rg does in snip search

## Goal

`snip search` reports a file whose name is a Windows device, met while walking, as rg 16.0.0 does.

## Context

Found in BL-067, measured on rg 16.0.0 on Windows with a regular file named `nul`, which Git Bash can create (`printf x > nul` does so there): `rg --sort path hello` prints `rg: ./nul: Incorrect function. (os error 1)` on standard error and exits 2, even when other files match, because it opens the relative path, which names the device. snip reports nothing and exits 0. Measure `aux`, `con` and `nul.txt` as well, and a search given an absolute path, before choosing the rule; opening `con` may wait for the console, so give the run a timeout.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: a regular file named like a Windows device is rare. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- A walked file named `nul` gives rg 16.0.0's standard error and exit code on Windows, in a unit test marked for Windows, and is searched as any other file elsewhere.
- The KnownDifferences.txt line tagged BL-493 is removed.
- The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): a regular file named like a Windows device is rare.
