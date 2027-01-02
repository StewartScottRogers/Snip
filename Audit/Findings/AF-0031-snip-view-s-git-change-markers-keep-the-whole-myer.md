---
id: AF-0031
title: snip view's Git change markers keep the whole Myers trace and run out of memory on a rewritten file
auditor: security
severity: High
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: security:Original/Bat/Snip.Bat.Decorations.UnitLibrary/Changes/MyersDiff.cs:Search:resource-blowup
reproduction: none
task: BL-1098
tasks: BL-1098
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0031 - snip view's Git change markers keep the whole Myers trace and run out of memory on a rewritten file

## Summary

High finding from the security auditor at `Original/Bat/Snip.Bat.Decorations.UnitLibrary/Changes/MyersDiff.cs:76`: snip view's Git change markers keep the whole Myers trace and run out of memory on a rewritten file.

## Evidence

Location: `Original/Bat/Snip.Bat.Decorations.UnitLibrary/Changes/MyersDiff.cs:76`

Search adds a copy of the frontier, `trace.Add(v[(max + 1 - d)..(max + 2 + d)])`, for every edit distance d, so memory grows with the square of the number of changed lines, with no bound or heuristic. In a repository whose committed f.txt is `seq 1 60000` and whose working copy is `seq 100001 160000`, `snip view --color=always --decorations=always -r 1:5 f.txt` ended `Out of memory.` (exit 127) under a 2 GB heap limit. bat 0.27.0 printed the five lines in 0.34 s.

## Reproduction

Run from the repository root:

```powershell
$env:DOTNET_GCHeapHardLimit='0x80000000'; $d="$env:TEMP\snipmyers"; git init -q $d; Set-Content "$d\f.txt" (1..60000); git -C $d add f.txt; git -C $d -c user.name=a -c user.email=a@b commit -qm x; Set-Content "$d\f.txt" (100001..160000); dotnet run --project Hosts/Snip/Snip.Console -c Release -p:PublishAot=false -- view --color=always --decorations=always --terminal-width=80 -r 1:5 "$d\f.txt"
```

- Expected: The first five lines with change markers, exit 0, as bat 0.27.0 gives.
- Actual: `Out of memory.` and no output.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
