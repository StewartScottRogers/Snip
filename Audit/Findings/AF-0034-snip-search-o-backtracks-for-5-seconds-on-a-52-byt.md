---
id: AF-0034
title: snip search -o backtracks for 5 seconds on a 52-byte file before falling back to the linear engine
auditor: security
severity: Medium
status: deferred
reason: Bounded, and as ADR-0301 decided (Snippy Cookbook Author)
key: security:Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/MatcherOptions.cs:LinearFallbackLimit:resource-blowup
reproduction: none
task: none
tasks:
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0034 - snip search -o backtracks for 5 seconds on a 52-byte file before falling back to the linear engine

## Summary

Medium finding from the security auditor at `Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/MatcherOptions.cs:55`: snip search -o backtracks for 5 seconds on a 52-byte file before falling back to the linear engine.

## Evidence

Location: `Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/MatcherOptions.cs:55`

Match positions come from .NET's backtracking engine until a search exceeds `LinearFallbackLimit` = 5 s (CompiledPattern.SearchWithLimit). `search -o '(a|aa)*c?b|a'` on 50 `a`s took 5.66 s and 5.60 s in two runs; rg 16.0.0, which is linear-time, took 0.29 s and 0.20 s with identical output. Phase 2: explained by ADR-0301.

## Reproduction

Run from the repository root:

```powershell
[IO.File]::WriteAllText("$env:TEMP\as.txt", ('a' * 50) + "!`n"); Measure-Command { dotnet run --project Hosts/Snip/Snip.Console -c Release -p:PublishAot=false -- search -o '(a|aa)*c?b|a' "$env:TEMP\as.txt" }
```

- Expected: 50 matches in well under a second, as rg gives.
- Actual: The same 50 matches after about 5.6 s.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Bounded, and as ADR-0301 decided. Decided by the Snippy Cookbook Author.
