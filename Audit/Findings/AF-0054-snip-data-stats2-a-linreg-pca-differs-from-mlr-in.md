---
id: AF-0054
title: snip data stats2 -a linreg-pca differs from mlr in the last digits
auditor: conformance
severity: Low
status: deferred
reason: Stewart's own decision (ADR-0276) (Snippy Cookbook Author)
key: conformance:data:stats2-linreg-pca:stdout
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
# AF-0054 - snip data stats2 -a linreg-pca differs from mlr in the last digits

## Summary

Low finding from the conformance auditor at `Original/Miller/Snip.Miller.Verbs.Stats.UnitLibrary/Stats2/SymmetricMatrixEigensolver.cs`: snip data stats2 -a linreg-pca differs from mlr in the last digits.

## Evidence

Location: `Original/Miller/Snip.Miller.Verbs.Stats.UnitLibrary/Stats2/SymmetricMatrixEigensolver.cs`

Against Miller v6.24.0 (mlr 6.24.0), hand-written probe. For x = 1..5 and y = 0.72, 0.52, 0.33, 0.13, 0.86, mlr gives x_y_pca_m -0.01138978948901809 and snip -0.011389789489018089; other data changed the quality and the intercept in the last digit. corr, cov, r2 and linreg-ols matched. Phase 2: explained by ADR-0276: the eigensolver is Snip's own by Stewart's decision, and last digits can differ.

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; $f=[IO.Path]::GetTempFileName(); "x,y`n1,0.72`n2,0.52`n3,0.33`n4,0.13`n5,0.86" | Out-File -Encoding ascii $f; & $b\mlr.exe --icsv --ojson stats2 -a linreg-pca -f x,y $f; & $s data --icsv --ojson stats2 -a linreg-pca -f x,y $f
```

- Expected: "x_y_pca_m": -0.01138978948901809, from both.
- Actual: snip: "x_y_pca_m": -0.011389789489018089.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Stewart's own decision (ADR-0276). Decided by the Snippy Cookbook Author.
