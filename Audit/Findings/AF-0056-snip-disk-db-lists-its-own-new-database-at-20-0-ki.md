---
id: AF-0056
title: snip disk --db lists its own new database at 20.0 KiB where gdu lists it at 0 B
auditor: conformance
severity: Low
status: deferred
reason: Low difference in a rare case or wording; look again after archive (Snippy Cookbook Author)
key: conformance:disk:--db:stdout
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
# AF-0056 - snip disk --db lists its own new database at 20.0 KiB where gdu lists it at 0 B

## Summary

Low finding from the conformance auditor at `Original/Gdu/Snip.Gdu.Storage.UnitLibrary/ScanDatabase.cs`: snip disk --db lists its own new database at 20.0 KiB where gdu lists it at 0 B.

## Evidence

Location: `Original/Gdu/Snip.Gdu.Storage.UnitLibrary/ScanDatabase.cs`

Against gdu v6.0.0 (Version: v6.0.0), seed 944197 cases X30, X79, X290 and X293, reduced to --db dd . with the database inside the scanned folder. gdu shows '0 B dd' last; snip shows '20.0 KiB dd' first, so size and order differ. snip has written the file's tables before the scan reads its size. Phase 2: no ADR or KnownDifferences.txt line found for this; ADR-0205 covers the contents of the file.

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; $d=Join-Path $env:TEMP ([guid]::NewGuid()); [void](md $d); 'x' | Out-File -Encoding ascii "$d\a.txt"; Push-Location $d; & $b\gdu.exe -n -p --db dd .; Remove-Item "$d\dd"; & $s disk -n -p --db dd .; Pop-Location
```

- Expected: 3 B a.txt, then 0 B dd, from both.
- Actual: snip lists 20.0 KiB dd first.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Low difference in a rare case or wording; look again after archive. Decided by the Snippy Cookbook Author.
