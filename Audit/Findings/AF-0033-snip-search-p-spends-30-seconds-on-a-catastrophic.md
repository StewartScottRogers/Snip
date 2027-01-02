---
id: AF-0033
title: snip search -P spends 30 seconds on a catastrophic pattern that rg gives up on at once
auditor: security
severity: Medium
status: deferred
reason: Bounded, and as ADR-0301 decided (Snippy Cookbook Author)
key: security:Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/MatcherOptions.cs:BacktrackingLimit:resource-blowup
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
# AF-0033 - snip search -P spends 30 seconds on a catastrophic pattern that rg gives up on at once

## Summary

Medium finding from the security auditor at `Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/MatcherOptions.cs:52`: snip search -P spends 30 seconds on a catastrophic pattern that rg gives up on at once.

## Evidence

Location: `Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary/MatcherOptions.cs:52`

`BacktrackingLimit` is `TimeSpan.FromSeconds(30)`, a time limit instead of PCRE2's step count. `search -P '(a+)+$'` on a 52-byte file took 30.6 s; rg 16.0.0 took 0.22 s. Both ended with `PCRE2: error matching: match limit exceeded` and exit 2. The limit applies to each search, so several files or lines that hit it multiply the time. Phase 2: explained by ADR-0301, which gives a backtracking search up after 30 seconds.

## Reproduction

Run from the repository root:

```powershell
[IO.File]::WriteAllText("$env:TEMP\as.txt", ('a' * 50) + "!`n"); Measure-Command { dotnet run --project Hosts/Snip/Snip.Console -c Release -p:PublishAot=false -- search -P '(a+)+$' "$env:TEMP\as.txt" }
```

- Expected: The match limit error within a few seconds, as rg gives in 0.2 s.
- Actual: The same error after about 30 s.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Bounded, and as ADR-0301 decided. Decided by the Snippy Cookbook Author.
