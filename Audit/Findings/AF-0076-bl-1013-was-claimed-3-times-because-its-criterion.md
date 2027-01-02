---
id: AF-0076
title: BL-1013 was claimed 3 times because its criterion asked for behaviour csvkit itself refuses
auditor: process
severity: Low
status: deferred
reason: Record of a past run (Snippy Cookbook Author)
key: process:BL-1013:claims:redone-work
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
# AF-0076 - BL-1013 was claimed 3 times because its criterion asked for behaviour csvkit itself refuses

## Summary

Low finding from the process auditor at `Tasks/Done/2026-12-29/BL-1013-accept-pythonioencoding-with-an-error-handler-utf-8-surrogat.md:60`: BL-1013 was claimed 3 times because its criterion asked for behaviour csvkit itself refuses.

## Evidence

Location: `Tasks/Done/2026-12-29/BL-1013-accept-pythonioencoding-with-an-error-handler-utf-8-surrogat.md:60`

The first claim ended Blocked: csvkit 2.2.0 refuses utf-8:surrogateescape too. The task was deferred, brought back, claimed, requeued to reword the criterion, and claimed again. It ended with 'no product change'. The criterion was filed without first measuring the upstream.

## Reproduction

Run from the repository root:

```powershell
Select-String -Path Tasks\Done\2026-12-29\BL-1013-*.md -Pattern '-> Doing|Doing -> '
```

- Expected: At most two claims.
- Actual: Three claims, one Doing -> Backlog and one Doing -> Blocked.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Record of a past run. Decided by the Snippy Cookbook Author.
