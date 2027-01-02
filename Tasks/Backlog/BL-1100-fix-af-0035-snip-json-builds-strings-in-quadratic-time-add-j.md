---
id: BL-1100
title: Fix AF-0035: snip json builds strings in quadratic time: add, join and reduce over many strings do not finish where jq does at once
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqArithmetic.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1100 — Fix AF-0035: snip json builds strings in quadratic time: add, join and reduce over many strings do not finish where jq does at once

## Goal

The defect the audit office reported as AF-0035 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0035 (High, conformance auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqArithmetic.cs:15`

Location: `Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Engine/JqArithmetic.cs:15`

Against jq 1.8.2 (jq-1.8.2), large-input probe. String + String is new JqString(Text(left) + Text(right)), which copies everything built so far on every step; add and join in JqPrelude.cs are reduces over it. Arrays have a shared-structure path (JqArray.Concat), strings have none. reduce range(n) as $i ("";.+"abcdef")|length: snip took 1.9 s, 7.3 s and 33 s for n = 50000, 100000 and 200000; at 400000 jq finished in 0.13 s and snip was killed at 60 s (and at 30 s in the reproduction). [range(400000)|"abcdef"]|add|length: jq 0.2 s, snip killed at 60 s. map(.s)|join(",")|length on a 100,000-object array: jq 2.9 s, snip 48.5 s, over the tool's 30 s limit. Phase 2: no ADR or KnownDifferences.txt line found.

Reproduction, from the finding:

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; $f=[IO.Path]::GetTempFileName(); [IO.File]::WriteAllText($f,'reduce range(400000) as $i ("";.+"abcdef")|length'); foreach($x in @(@("$b\jq.exe","-n -f $f"),@($s,"json -n -f $f"))){ $p=Start-Process $x[0] $x[1] -NoNewWindow -PassThru; $null=$p.Handle; if($p.WaitForExit(30000)){"exit $($p.ExitCode)"}else{$p.Kill();'timeout'} }
```

- Expected: Both print 2400000 and exit 0, as jq 1.8.2 does.
- Actual: jq prints 2400000 and exit 0; snip prints nothing and is killed after 30 s (timeout).

The finding closes only when a later re-audit by the conformance auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
