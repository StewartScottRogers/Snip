---
id: AF-0022
title: No test notices when palette colour 255 is dropped from a carried ANSI state
auditor: quality
severity: High
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: quality:Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Ansi/FzfAnsiState.cs:AppendColour-le:surviving-mutant
reproduction: mutation Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Ansi/FzfAnsiState.cs:131:<=
task: BL-1089
tasks: BL-1089
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0022 - No test notices when palette colour 255 is dropped from a carried ANSI state

## Summary

High finding from the quality auditor at `Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Ansi/FzfAnsiState.cs:131`: No test notices when palette colour 255 is dropped from a carried ANSI state.

## Evidence

Location: `Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Ansi/FzfAnsiState.cs:131`

Changing 'colour is >= 0 and <= byte.MaxValue' to '< byte.MaxValue' survived. ToSequence would then write no code for colour 255, a valid 256-colour index. FzfFilterItem.WithColourState puts ToSequence's text in front of each field, so a line coloured with ESC[38;5;255m would lose that colour in later fields.

## Reproduction

Run from the repository root:

```powershell
powershell -NoProfile -File Audit/Tools/Invoke-MutationTest.ps1 -Site Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Ansi/FzfAnsiState.cs:131:<= -Member AppendColour -ExcludeBaselineFailures -TimeoutSeconds 600
```

- Expected: killed
- Actual: survived (seeded run, seed 944196)

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
