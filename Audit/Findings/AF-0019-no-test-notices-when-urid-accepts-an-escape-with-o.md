---
id: AF-0019
title: No test notices when @urid accepts an escape with one bad hex digit
auditor: quality
severity: High
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: quality:Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Formats/JqUriFormat.cs:Escaped-or:surviving-mutant
reproduction: mutation Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Formats/JqUriFormat.cs:55:||
task: BL-1086
tasks: BL-1086
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0019 - No test notices when @urid accepts an escape with one bad hex digit

## Summary

High finding from the quality auditor at `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Formats/JqUriFormat.cs:55`: No test notices when @urid accepts an escape with one bad hex digit.

## Evidence

Location: `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Formats/JqUriFormat.cs:55`

Changing 'high < 0 || low < 0' to '&&' survived. With a bad first digit the byte becomes (byte)((-1 << 4) | low), 0xF0 to 0xFF, which a later UTF-8 check usually refuses. It does not when valid continuation bytes follow: '%z0%9F%98%80' would decode to an emoji instead of failing with 'is not a valid uri encoding'. The tests' bad escapes (%zz, %2, %41%) fail either way, so an input jq refuses could be accepted unnoticed.

## Reproduction

Run from the repository root:

```powershell
powershell -NoProfile -File Audit/Tools/Invoke-MutationTest.ps1 -Site Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Formats/JqUriFormat.cs:55:|| -Member Escaped -ExcludeBaselineFailures -TimeoutSeconds 600
```

- Expected: killed
- Actual: survived (seeded run, seed 944196)

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
