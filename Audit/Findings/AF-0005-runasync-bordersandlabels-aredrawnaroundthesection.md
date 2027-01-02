---
id: AF-0005
title: RunAsync_BordersAndLabels_AreDrawnAroundTheSections looks for only one corner and one label
auditor: quality
severity: Low
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: quality:Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderScreenTests.cs:RunAsync_BordersAndLabels_AreDrawnAroundTheSections:weak-assertion
reproduction: none
task: BL-1072
tasks: BL-1072
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0005 - RunAsync_BordersAndLabels_AreDrawnAroundTheSections looks for only one corner and one label

## Summary

Low finding from the quality auditor at `Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderScreenTests.cs:186`: RunAsync_BordersAndLabels_AreDrawnAroundTheSections looks for only one corner and one label.

## Evidence

Location: `Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderScreenTests.cs:186`

The finder is started with an outer border and label, a list label, and a header and footer with inline borders. The only check is SeesAsync("┌", " all "): the outer border's corner and its own label. The list label ' files ', the header, the footer and every section border can disappear without this test failing.

## Reproduction

Run from the repository root:

```powershell
Select-String -Path Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderScreenTests.cs -Pattern 'RunAsync_BordersAndLabels_AreDrawnAroundTheSections' -Context 0,7
```

- Expected: The sections' borders and labels are asserted.
- Actual: await run.SeesAsync("┌", " all "); is the only check.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
