---
id: AF-0075
title: BL-920 was claimed 3 times: split for size, then claimed before its last part had landed
auditor: process
severity: Low
status: deferred
reason: Record of a past run (Snippy Cookbook Author)
key: process:BL-920:claims:redone-work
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
# AF-0075 - BL-920 was claimed 3 times: split for size, then claimed before its last part had landed

## Summary

Low finding from the process auditor at `Tasks/Done/2026-12-28/BL-920-start-a-program-with-its-path-and-its-name-given-apart-as-th.md:49`: BL-920 was claimed 3 times: split for size, then claimed before its last part had landed.

## Evidence

Location: `Tasks/Done/2026-12-28/BL-920-start-a-program-with-its-path-and-its-name-given-apart-as-th.md:49`

Claimed on 12-27 and split (Doing -> Deferred). Claimed again on 12-28 and requeued because 'Its last part is BL-1003, still running'. Claimed a third time only to check the criteria. The second claim could not finish while BL-1003 was open.

## Reproduction

Run from the repository root:

```powershell
Select-String -Path Tasks\Done\2026-12-28\BL-920-*.md -Pattern '-> Doing|Doing -> '
```

- Expected: At most two claims.
- Actual: Three claims, one Doing -> Backlog and one Doing -> Deferred.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Record of a past run. Decided by the Snippy Cookbook Author.
