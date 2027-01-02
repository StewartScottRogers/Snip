---
id: AF-0071
title: Seven CI runs failed over 3 hours on 12-31 (01:11Z to 04:44Z) and no task was filed for the failure
auditor: process
severity: Low
status: deferred
reason: Record of a past run (Snippy Cookbook Author)
key: process:logs:run-52869322635:ci-red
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
# AF-0071 - Seven CI runs failed over 3 hours on 12-31 (01:11Z to 04:44Z) and no task was filed for the failure

## Summary

Low finding from the process auditor at `logs/ci-runs.json`: Seven CI runs failed over 3 hours on 12-31 (01:11Z to 04:44Z) and no task was filed for the failure.

## Evidence

Location: `logs/ci-runs.json`

ciRedSpells: 212.77 minutes, turned red by run 52869322635 (commit b6ea3830, ended 12-31T01:11:27Z). Runs 52870505565, 52880178951, 52888180341, 52888233473, 52895436967 and 52895480279 also failed. No task file names any of them, and the only tasks added in the spell are feature tasks (BL-1032 to BL-1034 era, commit 8fdc091f). The apparent fix is a2611023 at 04:31Z, 'test(console): know GNU diff's refusal wording on Linux and macOS', 200 minutes after the first failed run ended; it cites no task. The green run is 52901861877 at 04:44Z. That this was the failing test is inferred from the commit.

## Reproduction

Run from the repository root:

```powershell
powershell -NoProfile -File Audit/Tools/Measure-FactoryProcess.ps1 -Since 2026-12-26 -LogRoot ..\logs -CiRunsJson ..\logs\ci-runs.json; Get-ChildItem Tasks -Recurse -Filter *.md | Select-String '52869322635|52870505565|52880178951|52888180341|52888233473|52895436967|52895480279'; git log -1 --date=iso --format='%h %cd %s' a2611023
```

- Expected: A task filed or a green run within 30 minutes of 01:11Z.
- Actual: A 212.77-minute spell, no task naming any of the runs, and a fix commit at 04:31Z.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Record of a past run. Decided by the Snippy Cookbook Author.
