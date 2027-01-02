---
id: AF-0064
title: Truthfulness.md names Documentation/Product/Requirements.md as a source of statements, and no such file exists
auditor: truthfulness
severity: High
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: truthfulness:Audit/Instructions/Truthfulness.md:Requirements.md:false-statement
reproduction: none
task: BL-1114
tasks: BL-1114
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0064 - Truthfulness.md names Documentation/Product/Requirements.md as a source of statements, and no such file exists

## Summary

High finding from the truthfulness auditor at `Audit/Instructions/Truthfulness.md:66`: Truthfulness.md names Documentation/Product/Requirements.md as a source of statements, and no such file exists.

## Evidence

Location: `Audit/Instructions/Truthfulness.md:66`

Step 3 tells the auditor to pick statements from README.md, CLAUDE.md files and 'Documentation/Product/Requirements.md'. Documentation/Product holds only Project-Brief.md, Technical-Requirements.md and Upstreams/. An auditor following the method cannot read the file it names and has to guess which document is meant.

## Reproduction

Run from the repository root:

```powershell
Test-Path Documentation/Product/Requirements.md; Get-ChildItem Documentation/Product -Name
```

- Expected: True: the file the method names is there.
- Actual: False; the folder lists Project-Brief.md, Technical-Requirements.md and Upstreams.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
