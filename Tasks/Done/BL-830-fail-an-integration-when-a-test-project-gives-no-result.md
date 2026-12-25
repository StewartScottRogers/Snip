---
id: BL-830
title: Fail an integration when a test project gives no result
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [.claude/skills/parallel-lanes/Integrate-Task.ps1, .claude/skills/parallel-lanes/Test-Affected.ps1, .claude/skills/parallel-lanes/TestResults.ps1, .claude/skills/parallel-lanes/Test-LaneScripts.ps1]
requirement: none
created: 2026-12-23
completed: 2026-12-25
---
# BL-830 — Fail an integration when a test project gives no result

## Goal

`Integrate-Task.ps1` pushes only when every test project it chose reported a passed result, and its count of them is right.

## Context

Found when BL-576 was integrated: the script said "Testing 119 projects. Passed: 118 assemblies." All 119 had passed. `dotnet test` had printed two results on one line, and the script counts lines that hold `Passed!`, not results.

Reading it showed a gap: the script trusts the exit code of `dotnet test` alone and only prints the count, so a project that ran no test or gave no result would be pushed unnoticed. `Test-Affected.ps1` already names such a project and exits 5.

## Acceptance criteria

- [x] `Integrate-Task.ps1` names each chosen project without a passed result and exits 5 without pushing, shown in `Test-LaneScripts.ps1`.
- [x] Two results on one line count as two, shown in `Test-LaneScripts.ps1`.
- [x] `Test-LaneScripts.ps1` passes on Windows and on Linux.

## Notes

- Project names can hold digits (`Snip.Csvkit.In2csv.UnitTests`), and a line can lose the end of its first result.
- `touches` was widened: both scripts now run the tests through `TestResults.ps1`, which reads the .trx file of each project instead of the console text. `Test-Affected.ps1` did so on its own before.
- A project counts as having no fast test, and stops nothing, when all its tests are skipped on the platform or its source holds none. It is named. One whose tests exist but did not run stops the push.
- Measured with real MSTest projects: a run that matches no test, or a skipped one, exits 0; a host that ends early leaves a .trx with the outcome Failed.
- Both scripts load what they need at their start, so a rebase that replaces the files while they run changes nothing for them; `Test-LaneScripts.ps1` shows it.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 21c4703d 51cd0218 9cefa96a.
- 2026-12-25: Doing -> Done. integration names each project without a passed result; script tests pass on Windows and Linux
