---
id: BL-1118
title: Fix AF-0068: ADR-0598 still says snip search ends a search quietly when output cannot be written; since ADR-0599 it reports the error and exits 2
priority: Low
assignee: Claude
pipeline: docs
depends-on: []
touches: [Documentation/Planning/Decisions/ADR-0598-output-that-cannot-be-written-ends-each-command-as-its-upstream-ends.md]
requirement: none
created: 2027-01-02
completed:
---
# BL-1118 — Fix AF-0068: ADR-0598 still says snip search ends a search quietly when output cannot be written; since ADR-0599 it reports the error and exits 2

## Goal

The defect the audit office reported as AF-0068 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0068 (Low, truthfulness auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Documentation/Planning/Decisions/ADR-0598-output-that-cannot-be-written-ends-each-command-as-its-upstream-ends.md:24`

Location: `Documentation/Planning/Decisions/ADR-0598-output-that-cannot-be-written-ends-each-command-as-its-upstream-ends.md:24`

Line 24, under Consequences: '`snip search` still ends a search quietly (a task)'. The code no longer does so: RipgrepRun.cs catches OutputUnwritableException at line 188 and calls ReportUnwritable, which reports '<path>: <reason>' through messages.ReportError, and RipgrepMessages documents that as making the exit code 2. ADR-0599 records the change, but ADR-0598 is still plainly Accepted with no note that the sentence was superseded.

Reproduction, from the finding:

Run from the repository root:

```powershell
Select-String -Path Documentation/Planning/Decisions/ADR-0598*.md -Pattern 'ends a search quietly'; Select-String -Path Original/Ripgrep/Snip.Ripgrep.UnitLibrary/RipgrepRun.cs -Pattern 'ReportUnwritable'
```

- Expected: ADR-0598 says that ADR-0599 changed this, or does not state the old behaviour as current.
- Actual: ADR-0598:24 says snip search still ends a search quietly; RipgrepRun.cs calls ReportUnwritable for a failed write and defines it to report an error.

The finding closes only when a later re-audit by the truthfulness auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
- 2027-01-02: Backlog -> Deferred. Low priority (CLAUDE.md, task board rules); take it when no Normal or High work is ready.
