---
id: BL-1095
title: Fix AF-0028: snip json runs a backtracking regex with no limit at the command line and hangs where jq gives up
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqRegexPatience.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1095 — Fix AF-0028: snip json runs a backtracking regex with no limit at the command line and hangs where jq gives up

## Goal

The defect the audit office reported as AF-0028 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0028 (High, security auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqRegexPatience.cs:23`

Location: `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqRegexPatience.cs:23`

Line 23: `cancellation.CanBeCanceled ? Moment : Regex.InfiniteMatchTimeout`, and JqCompiledRegex builds a backtracking `Regex` with that limit. Probe `snip json -n '"a"*50 + "!" | test("(a+)+$")'` was killed at 60 s (exit 124, no output). The pinned jq 1.8.2 ended in 0.26 s with exit 5, `Regex failure: retry-limit-in-match over`. Phase 2: ADR-0449 words a search Oniguruma gives up on in that form, but only for .NET failures; ADR-0439 concerns cancellation. Neither bounds this search.

Reproduction, from the finding:

Run from the repository root:

```powershell
Set-Content -Encoding ascii "$env:TEMP\redos.jq" '"a"*50 + "!" | test("(a+)+$")'; dotnet run --project Hosts/Snip/Snip.Console -c Release -p:PublishAot=false -- json -n -f "$env:TEMP\redos.jq"
```

- Expected: Ends within a second with exit 5 and `Regex failure: retry-limit-in-match over`, as jq 1.8.2 does.
- Actual: Still running after 60 s, with no output.

The finding closes only when a later re-audit by the security auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
