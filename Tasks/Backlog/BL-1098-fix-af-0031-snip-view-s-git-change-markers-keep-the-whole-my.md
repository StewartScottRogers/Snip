---
id: BL-1098
title: Fix AF-0031: snip view's Git change markers keep the whole Myers trace and run out of memory on a rewritten file
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Bat/Snip.Bat.Decorations.UnitLibrary/Changes/MyersDiff.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1098 — Fix AF-0031: snip view's Git change markers keep the whole Myers trace and run out of memory on a rewritten file

## Goal

The defect the audit office reported as AF-0031 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0031 (High, security auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Bat/Snip.Bat.Decorations.UnitLibrary/Changes/MyersDiff.cs:76`

Location: `Original/Bat/Snip.Bat.Decorations.UnitLibrary/Changes/MyersDiff.cs:76`

Search adds a copy of the frontier, `trace.Add(v[(max + 1 - d)..(max + 2 + d)])`, for every edit distance d, so memory grows with the square of the number of changed lines, with no bound or heuristic. In a repository whose committed f.txt is `seq 1 60000` and whose working copy is `seq 100001 160000`, `snip view --color=always --decorations=always -r 1:5 f.txt` ended `Out of memory.` (exit 127) under a 2 GB heap limit. bat 0.27.0 printed the five lines in 0.34 s.

Reproduction, from the finding:

Run from the repository root:

```powershell
$env:DOTNET_GCHeapHardLimit='0x80000000'; $d="$env:TEMP\snipmyers"; git init -q $d; Set-Content "$d\f.txt" (1..60000); git -C $d add f.txt; git -C $d -c user.name=a -c user.email=a@b commit -qm x; Set-Content "$d\f.txt" (100001..160000); dotnet run --project Hosts/Snip/Snip.Console -c Release -p:PublishAot=false -- view --color=always --decorations=always --terminal-width=80 -r 1:5 "$d\f.txt"
```

- Expected: The first five lines with change markers, exit 0, as bat 0.27.0 gives.
- Actual: `Out of memory.` and no output.

The finding closes only when a later re-audit by the security auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
