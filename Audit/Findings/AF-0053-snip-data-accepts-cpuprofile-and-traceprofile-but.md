---
id: AF-0053
title: snip data accepts --cpuprofile and --traceprofile but writes none of mlr's messages or profile
auditor: conformance
severity: Low
status: deferred
reason: Low difference in a rare case or wording; look again after archive (Snippy Cookbook Author)
key: conformance:data:--cpuprofile:stderr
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
# AF-0053 - snip data accepts --cpuprofile and --traceprofile but writes none of mlr's messages or profile

## Summary

Low finding from the conformance auditor at `Original/Miller/Snip.Miller.Options.UnitLibrary/MillerMiscFlags.cs:18`: snip data accepts --cpuprofile and --traceprofile but writes none of mlr's messages or profile.

## Evidence

Location: `Original/Miller/Snip.Miller.Options.UnitLibrary/MillerMiscFlags.cs:18`

Against Miller v6.24.0 (mlr 6.24.0), seed 944196 case A106 and seed 944197 cases X182, X296 and X306, reduced to --cpuprofile p and --traceprofile. mlr writes 'CPU profile started.', 'CPU profile finished.' and a go tool line on stderr and makes the file; snip writes nothing. With a profile path that is a directory (X296) mlr reports it and exits 0 at once, while snip goes on with the run. Phase 2: KnownDifferences.txt line 140 records it (BL-718). No ADR found.

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; $p=[IO.Path]::GetTempFileName(); 'a=1' | & $b\mlr.exe --cpuprofile $p cat; 'a=1' | & $s data --cpuprofile $p cat
```

- Expected: CPU profile started. / CPU profile finished. / go tool pprof ... on stderr beside the record, from both.
- Actual: snip prints only the record.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Low difference in a rare case or wording; look again after archive. Decided by the Snippy Cookbook Author.
