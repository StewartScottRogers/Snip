---
id: AF-0006
title: RunAsync_AnInlineSection_IsDrawnWithEveryListBorder never looks for the inline section's border
auditor: quality
severity: Low
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: quality:Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderScreenTests.cs:RunAsync_AnInlineSection_IsDrawnWithEveryListBorder:weak-assertion
reproduction: none
task: BL-1073
tasks: BL-1073
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0006 - RunAsync_AnInlineSection_IsDrawnWithEveryListBorder never looks for the inline section's border

## Summary

Low finding from the quality auditor at `Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderScreenTests.cs:197`: RunAsync_AnInlineSection_IsDrawnWithEveryListBorder never looks for the inline section's border.

## Evidence

Location: `Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderScreenTests.cs:197`

The three rows vary the list border and which section has an inline border, but the only check is SeesAsync("4/4", "NAME"): the counter and the header line's text. Neither depends on the border options, so a section drawn without its inline border would pass.

## Reproduction

Run from the repository root:

```powershell
Select-String -Path Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderScreenTests.cs -Pattern 'RunAsync_AnInlineSection_IsDrawnWithEveryListBorder' -Context 0,5
```

- Expected: The inline separator each row asks for is asserted.
- Actual: await run.SeesAsync("4/4", "NAME"); is the only check.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
