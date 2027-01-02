---
id: BL-1096
title: Fix AF-0029: snip json crashes out of memory on a huge string repeat that jq refuses
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqArithmetic.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1096 — Fix AF-0029: snip json crashes out of memory on a huge string repeat that jq refuses

## Goal

The defect the audit office reported as AF-0029 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0029 (High, security auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqArithmetic.cs:138`

Location: `Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqArithmetic.cs:138`

Repeat only rejects negative and NaN counts, clamps the count to int.MaxValue and concatenates with no bound on the result's length. `jq -n '"abc" * 1000000000 | length'` through snip ended `Out of memory.` with exit 127, and so did `[limit(3; "x" * 1000000000000)] | length`. jq 1.8.2 ended in about 0.1 s with exit 5, `Repeat string result too long`, which a program can catch.

Reproduction, from the finding:

Run from the repository root:

```powershell
$env:DOTNET_GCHeapHardLimit='0x80000000'; Set-Content -Encoding ascii "$env:TEMP\rep.jq" '"abc" * 1000000000 | length'; dotnet run --project Hosts/Snip/Snip.Console -c Release -p:PublishAot=false -- json -n -f "$env:TEMP\rep.jq"; $LASTEXITCODE
```

- Expected: Exit 5 with `jq: error (at <unknown>): Repeat string result too long`.
- Actual: `Out of memory.` and a crash exit code (127 from Git Bash).

The finding closes only when a later re-audit by the security auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
