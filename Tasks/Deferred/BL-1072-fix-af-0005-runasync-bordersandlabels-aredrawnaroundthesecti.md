---
id: BL-1072
title: Fix AF-0005: RunAsync_BordersAndLabels_AreDrawnAroundTheSections looks for only one corner and one label
priority: Low
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderScreenTests.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1072 — Fix AF-0005: RunAsync_BordersAndLabels_AreDrawnAroundTheSections looks for only one corner and one label

## Goal

The defect the audit office reported as AF-0005 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0005 (Low, quality auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderScreenTests.cs:186`

Location: `Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderScreenTests.cs:186`

The finder is started with an outer border and label, a list label, and a header and footer with inline borders. The only check is SeesAsync("┌", " all "): the outer border's corner and its own label. The list label ' files ', the header, the footer and every section border can disappear without this test failing.

Reproduction, from the finding:

Run from the repository root:

```powershell
Select-String -Path Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderScreenTests.cs -Pattern 'RunAsync_BordersAndLabels_AreDrawnAroundTheSections' -Context 0,7
```

- Expected: The sections' borders and labels are asserted.
- Actual: await run.SeesAsync("┌", " all "); is the only check.

The finding closes only when a later re-audit by the quality auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
- 2027-01-02: Backlog -> Deferred. Low priority (CLAUDE.md, task board rules); take it when no Normal or High work is ready.
