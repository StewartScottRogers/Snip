---
id: AF-0039
title: snip list accepts an invalid --ignore-glob pattern and lists everything where eza exits 3
auditor: conformance
severity: High
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: conformance:list:--ignore-glob:exit-code
reproduction: none
task: BL-1104
tasks: BL-1104
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0039 - snip list accepts an invalid --ignore-glob pattern and lists everything where eza exits 3

## Summary

High finding from the conformance auditor at `Original/Eza/Snip.Eza.Sorting.UnitLibrary/IgnoreGlob.cs:30`: snip list accepts an invalid --ignore-glob pattern and lists everything where eza exits 3.

## Evidence

Location: `Original/Eza/Snip.Eza.Sorting.UnitLibrary/IgnoreGlob.cs:30`

Against eza v0.23.5 (version checked by Set-DifferentialEnvironment.ps1), seed 944197 cases X175 and X187, reduced to -I '['. eza prints 'eza: Failed to parse glob pattern: Pattern syntax error near position 0: invalid range pattern' and exits 3 with nothing on stdout. snip lists the directory and exits 0. The same for a[, [a, [], [!], a|[, **x, a**b and ***. Parse only tokenizes and never refuses. Phase 2: no ADR or KnownDifferences.txt line for an invalid glob found.

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; & $b\eza.exe -I '[' Audit/Tools; "exit $LASTEXITCODE"; & $s list -I '[' Audit/Tools; "exit $LASTEXITCODE"
```

- Expected: eza: Failed to parse glob pattern: Pattern syntax error near position 0: invalid range pattern, exit 3, from both.
- Actual: snip lists the files of Audit/Tools and exits 0.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
