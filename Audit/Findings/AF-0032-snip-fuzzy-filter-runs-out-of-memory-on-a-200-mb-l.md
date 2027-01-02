---
id: AF-0032
title: snip fuzzy --filter runs out of memory on a 200 MB line that fzf filters
auditor: security
severity: High
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: security:Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfCandidateReader.cs:HugeLine:crash
reproduction: none
task: BL-1099
tasks: BL-1099
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0032 - snip fuzzy --filter runs out of memory on a 200 MB line that fzf filters

## Summary

High finding from the security auditor at `Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfCandidateReader.cs`: snip fuzzy --filter runs out of memory on a 200 MB line that fzf filters.

## Evidence

Location: `Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfCandidateReader.cs`

`snip fuzzy --filter=zz` with a 200,000,000-byte line of `a` and no line end on standard input ended `Out of memory.` (exit 127) with the .NET heap limited to 2 GB. It failed both times, in 1.3 s and 8.5 s. fzf 0.76.0 ended with exit 1 (no match) in under 1 s. `snip search` and `snip view` handled the same file. The location is the filter's input reader by name; I did not trace which allocation fails.

## Reproduction

Run from the repository root:

```powershell
$env:DOTNET_GCHeapHardLimit='0x80000000'; [IO.File]::WriteAllText("$env:TEMP\long.txt", ('a' * 200000000)); cmd /c "dotnet run --project Hosts/Snip/Snip.Console -c Release -p:PublishAot=false -- fuzzy --filter=zz < %TEMP%\long.txt"
```

- Expected: No output and exit 1, as fzf 0.76.0 gives.
- Actual: `Out of memory.` and a crash exit code.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
