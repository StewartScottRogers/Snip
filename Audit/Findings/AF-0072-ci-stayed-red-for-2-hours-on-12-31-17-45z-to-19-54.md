---
id: AF-0072
title: CI stayed red for 2 hours on 12-31 (17:45Z to 19:54Z) with no task filed; the failure was only noted afterwards
auditor: process
severity: Low
status: deferred
reason: Record of a past run (Snippy Cookbook Author)
key: process:logs:run-52997181342:ci-red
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
# AF-0072 - CI stayed red for 2 hours on 12-31 (17:45Z to 19:54Z) with no task filed; the failure was only noted afterwards

## Summary

Low finding from the process auditor at `logs/ci-runs.json`: CI stayed red for 2 hours on 12-31 (17:45Z to 19:54Z) with no task filed; the failure was only noted afterwards.

## Evidence

Location: `logs/ci-runs.json`

ciRedSpells: 128.75 minutes, turned red by run 52997181342 (commit 26ce4452, ended 12-31T17:45:37Z); runs 53008713338 and 53016183238 also failed. No task was added between BL-1037 (15:37Z) and BL-1042 (22:02Z). The fix a7a3dc88 ('write --help and --ai-help with LF line ends') landed at 19:11Z, 85 minutes after the first failed run ended. The only record is a note in BL-1038 ('Found by CI on the fixes'), committed with its Done move at 20:02Z (28d03b60). Whether the first run failed for the same line-end cause was not confirmed from its log.

## Reproduction

Run from the repository root:

```powershell
powershell -NoProfile -File Audit/Tools/Measure-FactoryProcess.ps1 -Since 2026-12-26 -LogRoot ..\logs -CiRunsJson ..\logs\ci-runs.json; Select-String -Path Tasks\Done\BL-1038-*.md -Pattern 'Found by CI'; git log --date=iso --format='%h %cd %s' -S'Found by CI on the fixes' -- Tasks
```

- Expected: The failure filed or covered by a task within 30 minutes of 17:45Z.
- Actual: A 128.75-minute spell; the failure is first recorded in a task at 20:02Z.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Record of a past run. Decided by the Snippy Cookbook Author.
