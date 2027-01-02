---
id: AF-0074
title: BL-972 was claimed 4 times: a session restart, then two waits on macOS CI and an approval
auditor: process
severity: Low
status: deferred
reason: Record of a past run (Snippy Cookbook Author)
key: process:BL-972:claims:redone-work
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
# AF-0074 - BL-972 was claimed 4 times: a session restart, then two waits on macOS CI and an approval

## Summary

Low finding from the process auditor at `Tasks/Done/2026-12-27/BL-972-expect-the-resolved-temporary-folder-in-snip-search-s-two-te.md:46`: BL-972 was claimed 4 times: a session restart, then two waits on macOS CI and an approval.

## Evidence

Location: `Tasks/Done/2026-12-27/BL-972-expect-the-resolved-temporary-folder-in-snip-search-s-two-te.md:46`

Four moves into Doing on 12-26 and 12-27. The first was requeued for a session restart with no work done. The next two ended Blocked: first for a macOS job and Stewart's approval of pinned rg on macOS, then for the macOS Integration run. The fourth closed it from run 52117122955.

## Reproduction

Run from the repository root:

```powershell
Select-String -Path Tasks\Done\2026-12-27\BL-972-*.md -Pattern '-> Doing|Doing -> '
```

- Expected: At most two claims.
- Actual: Four claims and one Doing -> Backlog.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Record of a past run. Decided by the Snippy Cookbook Author.
