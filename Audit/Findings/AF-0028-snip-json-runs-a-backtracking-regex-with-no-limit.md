---
id: AF-0028
title: snip json runs a backtracking regex with no limit at the command line and hangs where jq gives up
auditor: security
severity: High
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: security:Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqRegexPatience.cs:FirstLimit:backtracking-regex
reproduction: none
task: BL-1095
tasks: BL-1095
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0028 - snip json runs a backtracking regex with no limit at the command line and hangs where jq gives up

## Summary

High finding from the security auditor at `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqRegexPatience.cs:23`: snip json runs a backtracking regex with no limit at the command line and hangs where jq gives up.

## Evidence

Location: `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqRegexPatience.cs:23`

Line 23: `cancellation.CanBeCanceled ? Moment : Regex.InfiniteMatchTimeout`, and JqCompiledRegex builds a backtracking `Regex` with that limit. Probe `snip json -n '"a"*50 + "!" | test("(a+)+$")'` was killed at 60 s (exit 124, no output). The pinned jq 1.8.2 ended in 0.26 s with exit 5, `Regex failure: retry-limit-in-match over`. Phase 2: ADR-0449 words a search Oniguruma gives up on in that form, but only for .NET failures; ADR-0439 concerns cancellation. Neither bounds this search.

## Reproduction

Run from the repository root:

```powershell
Set-Content -Encoding ascii "$env:TEMP\redos.jq" '"a"*50 + "!" | test("(a+)+$")'; dotnet run --project Hosts/Snip/Snip.Console -c Release -p:PublishAot=false -- json -n -f "$env:TEMP\redos.jq"
```

- Expected: Ends within a second with exit 5 and `Regex failure: retry-limit-in-match over`, as jq 1.8.2 does.
- Actual: Still running after 60 s, with no output.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
