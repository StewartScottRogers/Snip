---
id: BL-1073
title: Fix AF-0006: RunAsync_AnInlineSection_IsDrawnWithEveryListBorder never looks for the inline section's border
priority: Low
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderScreenTests.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1073 — Fix AF-0006: RunAsync_AnInlineSection_IsDrawnWithEveryListBorder never looks for the inline section's border

## Goal

The defect the audit office reported as AF-0006 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0006 (Low, quality auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderScreenTests.cs:197`

Location: `Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderScreenTests.cs:197`

The three rows vary the list border and which section has an inline border, but the only check is SeesAsync("4/4", "NAME"): the counter and the header line's text. Neither depends on the border options, so a section drawn without its inline border would pass.

Reproduction, from the finding:

Run from the repository root:

```powershell
Select-String -Path Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderScreenTests.cs -Pattern 'RunAsync_AnInlineSection_IsDrawnWithEveryListBorder' -Context 0,5
```

- Expected: The inline separator each row asks for is asserted.
- Actual: await run.SeesAsync("4/4", "NAME"); is the only check.

The finding closes only when a later re-audit by the quality auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
- 2027-01-02: Backlog -> Deferred. Low priority (CLAUDE.md, task board rules); take it when no Normal or High work is ready.
