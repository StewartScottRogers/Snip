---
id: AF-0078
title: BL-883 was claimed 3 times while waiting for a macOS runner to show its rows
auditor: process
severity: Low
status: deferred
reason: Record of a past run (Snippy Cookbook Author)
key: process:BL-883:claims:redone-work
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
# AF-0078 - BL-883 was claimed 3 times while waiting for a macOS runner to show its rows

## Summary

Low finding from the process auditor at `Tasks/Done/2026-12-29/BL-883-compare-what-snip-disk-writes-to-a-terminal-on-macos-with-gd.md:50`: BL-883 was claimed 3 times while waiting for a macOS runner to show its rows.

## Evidence

Location: `Tasks/Done/2026-12-29/BL-883-compare-what-snip-disk-writes-to-a-terminal-on-macos-with-gd.md:50`

Claimed on 12-27 and blocked for a GitHub macOS run. Claimed on 12-28 and blocked again ('no macOS machine arrived'). Claimed a third time and passed on a macos-15 job (run 52266413930). The task was moved back from Blocked between claims while the run it needed had not arrived.

## Reproduction

Run from the repository root:

```powershell
Select-String -Path Tasks\Done\2026-12-29\BL-883-*.md -Pattern '-> Doing|Doing -> '
```

- Expected: At most two claims.
- Actual: Three claims.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Record of a past run. Decided by the Snippy Cookbook Author.
