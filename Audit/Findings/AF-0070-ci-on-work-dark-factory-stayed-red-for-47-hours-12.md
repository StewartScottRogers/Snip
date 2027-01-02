---
id: AF-0070
title: CI on work/dark-factory stayed red for 47 hours (12-28 00:18Z to 12-29 23:18Z), with a failure filed over 3 hours late
auditor: process
severity: Low
status: deferred
reason: Record of a past run (Snippy Cookbook Author)
key: process:logs:run-52184822466:ci-red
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
# AF-0070 - CI on work/dark-factory stayed red for 47 hours (12-28 00:18Z to 12-29 23:18Z), with a failure filed over 3 hours late

## Summary

Low finding from the process auditor at `logs/ci-runs.json`: CI on work/dark-factory stayed red for 47 hours (12-28 00:18Z to 12-29 23:18Z), with a failure filed over 3 hours late.

## Evidence

Location: `logs/ci-runs.json`

ciRedSpells: 2820.03 minutes, turned red by run 52184822466 (commit 92b4e931, ended 12-28T00:18:55Z). There are 19 non-infrastructure failed runs and no successful run until 52618011435. No CI-failure task was added within 30 minutes of 00:18:55Z. Run 52447703107 (commit 3c9e0ae7, ended 12-29T06:04:21Z) is the run that BL-1015 and BL-1016 record as 'First seen'. They were filed in commit 9c522997 at 12-29T09:18Z, 194 minutes later. BL-1015 records 11 of 916 Snip.Ripgrep.UnitTests failing on macOS. BL-1016 records SnipMcp_WorkerWhoseCollectorBreaks_EndsAtTheBreakpointWithNoAnswer. Other CI tasks (BL-997, BL-1002, BL-1005 to BL-1010) were filed during the spell. The test behind the first run was not identified, because CI run logs were not read.

## Reproduction

Run from the repository root:

```powershell
powershell -NoProfile -File Audit/Tools/Measure-FactoryProcess.ps1 -Since 2026-12-26 -LogRoot ..\logs -CiRunsJson ..\logs\ci-runs.json; Select-String -Path Tasks\Done\2026-12-29\BL-101[56]-*.md -Pattern 'First seen in CI run 52447703107'; git log -1 --date=iso --format='%h %cd %s' 9c522997
```

- Expected: Every failed run filed, covered or followed by a green run within 30 minutes of ending.
- Actual: A 2820-minute red spell; run 52447703107 ended 06:04Z and its tasks were filed at 09:18Z.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Record of a past run. Decided by the Snippy Cookbook Author.
