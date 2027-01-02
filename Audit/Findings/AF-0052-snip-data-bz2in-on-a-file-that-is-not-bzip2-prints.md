---
id: AF-0052
title: snip data --bz2in on a file that is not bzip2 prints nothing where mlr prints an empty record
auditor: conformance
severity: Low
status: deferred
reason: Low difference in a rare case or wording; look again after archive (Snippy Cookbook Author)
key: conformance:data:--bz2in:stdout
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
# AF-0052 - snip data --bz2in on a file that is not bzip2 prints nothing where mlr prints an empty record

## Summary

Low finding from the conformance auditor at `Original/Miller/Snip.Miller.Options.UnitLibrary/MillerInputHandlingFlags.cs:19`: snip data --bz2in on a file that is not bzip2 prints nothing where mlr prints an empty record.

## Evidence

Location: `Original/Miller/Snip.Miller.Options.UnitLibrary/MillerInputHandlingFlags.cs:19`

Against Miller v6.24.0 (mlr 6.24.0), seed 944197 cases X8 and X107, reduced to --bz2in --c2j head -n 1 c.csv on a plain CSV file. mlr prints one record with an empty name and value; snip prints nothing. Both exit 0. Without head mlr writes empty records for ever and snip ends, which is not counted against snip. Phase 2: KnownDifferences.txt line 48 (BL-701) records a related case, input cut short or damaged inside its compressed data. No ADR found.

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; $f=[IO.Path]::GetTempFileName(); "a,b`n1,2" | Out-File -Encoding ascii $f; & $b\mlr.exe --bz2in --c2j head -n 1 $f; "exit $LASTEXITCODE"; & $s data --bz2in --c2j head -n 1 $f; "exit $LASTEXITCODE"
```

- Expected: [ { "": "" } ] over five lines and exit 0, from both.
- Actual: snip prints nothing and exits 0.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Low difference in a rare case or wording; look again after archive. Decided by the Snippy Cookbook Author.
