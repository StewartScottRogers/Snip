---
id: AF-0073
title: BL-814 was claimed 3 times and requeued once (session restart, then a wait for a macOS job)
auditor: process
severity: Low
status: deferred
reason: Record of a past run (Snippy Cookbook Author)
key: process:BL-814:claims:redone-work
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
# AF-0073 - BL-814 was claimed 3 times and requeued once (session restart, then a wait for a macOS job)

## Summary

Low finding from the process auditor at `Tasks/Done/2026-12-27/BL-814-compare-snip-json-with-the-pinned-jq-on-the-macos-integratio.md:46`: BL-814 was claimed 3 times and requeued once (session restart, then a wait for a macOS job).

## Evidence

Location: `Tasks/Done/2026-12-27/BL-814-compare-snip-json-with-the-pinned-jq-on-the-macos-integratio.md:46`

The task log shows three Backlog -> Doing moves on 2026-12-26. The first was requeued ('Stopped just after the claim because the session restarts. No work was done'). The second ended Blocked waiting for a macOS Integration job. The third finished the unit test and document updates. No run logs exist, so the tool's tasksClaimedMoreThanOnce of 0 does not see this.

## Reproduction

Run from the repository root:

```powershell
Select-String -Path Tasks\Done\2026-12-27\BL-814-*.md -Pattern '-> Doing|Doing -> '
```

- Expected: At most two claims.
- Actual: Three claims and one Doing -> Backlog.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Record of a past run. Decided by the Snippy Cookbook Author.
