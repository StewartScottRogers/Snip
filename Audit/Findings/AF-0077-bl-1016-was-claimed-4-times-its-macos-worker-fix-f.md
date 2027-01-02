---
id: AF-0077
title: BL-1016 was claimed 4 times: its macOS worker fix failed in CI and could only be tried on hosted runners
auditor: process
severity: Low
status: deferred
reason: Record of a past run (Snippy Cookbook Author)
key: process:BL-1016:claims:redone-work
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
# AF-0077 - BL-1016 was claimed 4 times: its macOS worker fix failed in CI and could only be tried on hosted runners

## Summary

Low finding from the process auditor at `Tasks/Done/2026-12-29/BL-1016-on-macos-a-snip-mcp-worker-whose-collector-breaks-does-not-e.md:44`: BL-1016 was claimed 4 times: its macOS worker fix failed in CI and could only be tried on hosted runners.

## Evidence

Location: `Tasks/Done/2026-12-29/BL-1016-on-macos-a-snip-mcp-worker-whose-collector-breaks-does-not-e.md:44`

Four moves into Doing on 12-29. The first fix (60836391) still failed on macOS in run 52530760372. A diagnostic run (52544926243) followed, then the fix in 88333a41 was proven in run 52568404834. Each round waited on a queued macOS runner, as no Mac was at hand.

## Reproduction

Run from the repository root:

```powershell
Select-String -Path Tasks\Done\2026-12-29\BL-1016-*.md -Pattern '-> Doing|Doing -> '
```

- Expected: At most two claims.
- Actual: Four claims.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Record of a past run. Decided by the Snippy Cookbook Author.
