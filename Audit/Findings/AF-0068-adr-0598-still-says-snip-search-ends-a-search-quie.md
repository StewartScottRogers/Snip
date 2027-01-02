---
id: AF-0068
title: ADR-0598 still says snip search ends a search quietly when output cannot be written; since ADR-0599 it reports the error and exits 2
auditor: truthfulness
severity: Low
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: truthfulness:Documentation/Planning/Decisions/ADR-0598-output-that-cannot-be-written-ends-each-command-as-its-upstream-ends.md:search-ends-quietly:stale-adr
reproduction: none
task: BL-1118
tasks: BL-1118
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0068 - ADR-0598 still says snip search ends a search quietly when output cannot be written; since ADR-0599 it reports the error and exits 2

## Summary

Low finding from the truthfulness auditor at `Documentation/Planning/Decisions/ADR-0598-output-that-cannot-be-written-ends-each-command-as-its-upstream-ends.md:24`: ADR-0598 still says snip search ends a search quietly when output cannot be written; since ADR-0599 it reports the error and exits 2.

## Evidence

Location: `Documentation/Planning/Decisions/ADR-0598-output-that-cannot-be-written-ends-each-command-as-its-upstream-ends.md:24`

Line 24, under Consequences: '`snip search` still ends a search quietly (a task)'. The code no longer does so: RipgrepRun.cs catches OutputUnwritableException at line 188 and calls ReportUnwritable, which reports '<path>: <reason>' through messages.ReportError, and RipgrepMessages documents that as making the exit code 2. ADR-0599 records the change, but ADR-0598 is still plainly Accepted with no note that the sentence was superseded.

## Reproduction

Run from the repository root:

```powershell
Select-String -Path Documentation/Planning/Decisions/ADR-0598*.md -Pattern 'ends a search quietly'; Select-String -Path Original/Ripgrep/Snip.Ripgrep.UnitLibrary/RipgrepRun.cs -Pattern 'ReportUnwritable'
```

- Expected: ADR-0598 says that ADR-0599 changed this, or does not state the old behaviour as current.
- Actual: ADR-0598:24 says snip search still ends a search quietly; RipgrepRun.cs calls ReportUnwritable for a failed write and defines it to report an error.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
