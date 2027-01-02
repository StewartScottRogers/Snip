---
id: AF-0069
title: The parallel-lane work left no lane, run or coordinator logs, so five of the six process rules cannot be measured
auditor: process
severity: Low
status: deferred
reason: Record of a past run (Snippy Cookbook Author)
key: process:logs:lane-logs:unmeasured
reproduction: none
task: none
tasks:
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0069 - The parallel-lane work left no lane, run or coordinator logs, so five of the six process rules cannot be measured

## Summary

Low finding from the process auditor at `logs/ci-runs.json`: The parallel-lane work left no lane, run or coordinator logs, so five of the six process rules cannot be measured.

## Evidence

Location: `logs/ci-runs.json`

The log folder holds one file, ci-runs.json. Measure-FactoryProcess.ps1 -Since 2026-12-26 gives tasksDone 0, laneMinutes 0, costUsd 0, tokensInput 0, an empty tasks list and empty unfinishedRuns. Git in the same window has 174 commits whose subject contains 'for a parallel lane', so lanes did run. Lane time, waits, cost, tokens, task duration and unfinished runs are therefore unknown, not zero. No coordinator 'ci' trace lines exist either, so time-to-file had to be inferred from task files and commits.

## Reproduction

Run from the repository root:

```powershell
Get-ChildItem ..\logs; powershell -NoProfile -File Audit/Tools/Measure-FactoryProcess.ps1 -Since 2026-12-26 -LogRoot ..\logs -CiRunsJson ..\logs\ci-runs.json; (git log --since=2026-12-26 --format=%s | Select-String 'for a parallel lane').Count
```

- Expected: Lane traces and run logs for the lanes that ran, and non-zero tasksDone, laneMinutes and costUsd.
- Actual: Only ci-runs.json; tasksDone 0, laneMinutes 0, costUsd 0; 174 lane claim commits.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Record of a past run. Decided by the Snippy Cookbook Author.
