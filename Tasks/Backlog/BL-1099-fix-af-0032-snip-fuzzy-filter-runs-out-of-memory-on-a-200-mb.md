---
id: BL-1099
title: Fix AF-0032: snip fuzzy --filter runs out of memory on a 200 MB line that fzf filters
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfCandidateReader.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1099 — Fix AF-0032: snip fuzzy --filter runs out of memory on a 200 MB line that fzf filters

## Goal

The defect the audit office reported as AF-0032 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0032 (High, security auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfCandidateReader.cs`

Location: `Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfCandidateReader.cs`

`snip fuzzy --filter=zz` with a 200,000,000-byte line of `a` and no line end on standard input ended `Out of memory.` (exit 127) with the .NET heap limited to 2 GB. It failed both times, in 1.3 s and 8.5 s. fzf 0.76.0 ended with exit 1 (no match) in under 1 s. `snip search` and `snip view` handled the same file. The location is the filter's input reader by name; I did not trace which allocation fails.

Reproduction, from the finding:

Run from the repository root:

```powershell
$env:DOTNET_GCHeapHardLimit='0x80000000'; [IO.File]::WriteAllText("$env:TEMP\long.txt", ('a' * 200000000)); cmd /c "dotnet run --project Hosts/Snip/Snip.Console -c Release -p:PublishAot=false -- fuzzy --filter=zz < %TEMP%\long.txt"
```

- Expected: No output and exit 1, as fzf 0.76.0 gives.
- Actual: `Out of memory.` and a crash exit code.

The finding closes only when a later re-audit by the security auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
