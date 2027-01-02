---
id: AF-0029
title: snip json crashes out of memory on a huge string repeat that jq refuses
auditor: security
severity: High
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: security:Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqArithmetic.cs:Repeat:crash
reproduction: none
task: BL-1096
tasks: BL-1096
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0029 - snip json crashes out of memory on a huge string repeat that jq refuses

## Summary

High finding from the security auditor at `Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqArithmetic.cs:138`: snip json crashes out of memory on a huge string repeat that jq refuses.

## Evidence

Location: `Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqArithmetic.cs:138`

Repeat only rejects negative and NaN counts, clamps the count to int.MaxValue and concatenates with no bound on the result's length. `jq -n '"abc" * 1000000000 | length'` through snip ended `Out of memory.` with exit 127, and so did `[limit(3; "x" * 1000000000000)] | length`. jq 1.8.2 ended in about 0.1 s with exit 5, `Repeat string result too long`, which a program can catch.

## Reproduction

Run from the repository root:

```powershell
$env:DOTNET_GCHeapHardLimit='0x80000000'; Set-Content -Encoding ascii "$env:TEMP\rep.jq" '"abc" * 1000000000 | length'; dotnet run --project Hosts/Snip/Snip.Console -c Release -p:PublishAot=false -- json -n -f "$env:TEMP\rep.jq"; $LASTEXITCODE
```

- Expected: Exit 5 with `jq: error (at <unknown>): Repeat string result too long`.
- Actual: `Out of memory.` and a crash exit code (127 from Git Bash).

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
