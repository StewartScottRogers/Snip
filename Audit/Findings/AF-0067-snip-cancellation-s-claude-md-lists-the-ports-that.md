---
id: AF-0067
title: Snip.Cancellation's CLAUDE.md lists the ports that use it and leaves out diff
auditor: truthfulness
severity: Low
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: truthfulness:Shared/Cancellation/Snip.Cancellation.UnitLibrary/CLAUDE.md:ports-that-use-it:false-statement
reproduction: none
task: BL-1117
tasks: BL-1117
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0067 - Snip.Cancellation's CLAUDE.md lists the ports that use it and leaves out diff

## Summary

Low finding from the truthfulness auditor at `Shared/Cancellation/Snip.Cancellation.UnitLibrary/CLAUDE.md:3`: Snip.Cancellation's CLAUDE.md lists the ports that use it and leaves out diff.

## Evidence

Location: `Shared/Cancellation/Snip.Cancellation.UnitLibrary/CLAUDE.md:3`

Line 3: 'Miller, bat, jq, csvkit, duff, eza and ripgrep use it'. Snip.Diff.UnitLibrary.csproj:8 references Snip.Cancellation.UnitLibrary, DiffCommand.cs:114 makes a CancellableCalls for the run and DiffSession.cs:56 exposes it. Someone judging which ports a change to this shared layer reaches would miss snip diff.

## Reproduction

Run from the repository root:

```powershell
Select-String -Path Shared/Cancellation/Snip.Cancellation.UnitLibrary/CLAUDE.md -Pattern 'use it'; Select-String -Path Original/Diff/Snip.Diff.UnitLibrary/*.cs -Pattern 'CancellableCalls'
```

- Expected: The list of ports names every port that uses CancellableCalls, diff among them.
- Actual: The list names Miller, bat, jq, csvkit, duff, eza and ripgrep; DiffCommand.cs:114 and DiffSession.cs:14 and 56 use CancellableCalls.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
