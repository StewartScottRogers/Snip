---
id: AF-0058
title: snip search reports an empty --ignore-file or -f path as os error 5 where rg says os error 3
auditor: conformance
severity: Low
status: deferred
reason: Low difference in a rare case or wording; look again after archive (Snippy Cookbook Author)
key: conformance:search:empty-file-name:stderr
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
# AF-0058 - snip search reports an empty --ignore-file or -f path as os error 5 where rg says os error 3

## Summary

Low finding from the conformance auditor at `Original/Ripgrep/Snip.Ripgrep.UnitLibrary/FileSystemErrorText.cs:21`: snip search reports an empty --ignore-file or -f path as os error 5 where rg says os error 3.

## Evidence

Location: `Original/Ripgrep/Snip.Ripgrep.UnitLibrary/FileSystemErrorText.cs:21`

Against ripgrep 16.0.0 (ripgrep 16.0.0 (rev 669cb4c755)), seed 944196 cases A9 and A98 and seed 944197 cases X3, X63, X78, X91, X175, X191, X199 and X203, reduced to an empty --ignore-file, --in0 or -f value. rg: 'rg: : The system cannot find the path specified. (os error 3)'; snip: 'rg: : Access is denied. (os error 5)'. Exit codes match. Phase 2: no ADR or KnownDifferences.txt line found.

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; & $b\rg.exe --ignore-file= -c x README.md; & $s search --ignore-file= -c x README.md
```

- Expected: rg: : The system cannot find the path specified. (os error 3), from both.
- Actual: snip: rg: : Access is denied. (os error 5).

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Low difference in a rare case or wording; look again after archive. Decided by the Snippy Cookbook Author.
