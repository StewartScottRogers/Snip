---
id: BL-1117
title: Fix AF-0067: Snip.Cancellation's CLAUDE.md lists the ports that use it and leaves out diff
priority: Low
assignee: Claude
pipeline: docs
depends-on: []
touches: [Shared/Cancellation/Snip.Cancellation.UnitLibrary/CLAUDE.md]
requirement: none
created: 2027-01-02
completed:
---
# BL-1117 — Fix AF-0067: Snip.Cancellation's CLAUDE.md lists the ports that use it and leaves out diff

## Goal

The defect the audit office reported as AF-0067 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0067 (Low, truthfulness auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Shared/Cancellation/Snip.Cancellation.UnitLibrary/CLAUDE.md:3`

Location: `Shared/Cancellation/Snip.Cancellation.UnitLibrary/CLAUDE.md:3`

Line 3: 'Miller, bat, jq, csvkit, duff, eza and ripgrep use it'. Snip.Diff.UnitLibrary.csproj:8 references Snip.Cancellation.UnitLibrary, DiffCommand.cs:114 makes a CancellableCalls for the run and DiffSession.cs:56 exposes it. Someone judging which ports a change to this shared layer reaches would miss snip diff.

Reproduction, from the finding:

Run from the repository root:

```powershell
Select-String -Path Shared/Cancellation/Snip.Cancellation.UnitLibrary/CLAUDE.md -Pattern 'use it'; Select-String -Path Original/Diff/Snip.Diff.UnitLibrary/*.cs -Pattern 'CancellableCalls'
```

- Expected: The list of ports names every port that uses CancellableCalls, diff among them.
- Actual: The list names Miller, bat, jq, csvkit, duff, eza and ripgrep; DiffCommand.cs:114 and DiffSession.cs:14 and 56 use CancellableCalls.

The finding closes only when a later re-audit by the truthfulness auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
- 2027-01-02: Backlog -> Deferred. Low priority (CLAUDE.md, task board rules); take it when no Normal or High work is ready.
