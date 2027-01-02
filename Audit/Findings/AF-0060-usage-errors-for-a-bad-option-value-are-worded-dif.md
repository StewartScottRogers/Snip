---
id: AF-0060
title: Usage errors for a bad option value are worded differently in snip view, find and list
auditor: conformance
severity: Low
status: deferred
reason: Partly worded for licence reasons (ADR-0275); look again after archive (Snippy Cookbook Author)
key: conformance:view:option-value-errors:stderr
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
# AF-0060 - Usage errors for a bad option value are worded differently in snip view, find and list

## Summary

Low finding from the conformance auditor at `Original/Bat/Snip.Bat.Options.UnitLibrary/BatCommandLineErrors.cs:61`: Usage errors for a bad option value are worded differently in snip view, find and list.

## Evidence

Location: `Original/Bat/Snip.Bat.Options.UnitLibrary/BatCommandLineErrors.cs:61`

Exit codes match in every case. bat v0.27.0 (bat 0.27.0 (a1a7917)): the line "tip: a similar value exists: 'never'" is missing in snip view: all 88 differing bat cases of the seed 944196 tool run (whose arguments the tool had joined to --paging=never), case F77, and seed 944197 cases X28, X74, X82, X141, X254, X270, X271 and X274. fd v10.5.2 (fd 10.5.2): the same tip is missing for --type fil, and an empty --type says "invalid value ''" where fd says 'a value is required' (X11, X188, X296; FileTypeValueParser.cs:40). eza v0.23.5: the advice below a refused --time-style has other words (A33, A83, X35, X58, X88, X150, X213, X260; EzaUsageErrors.cs:64), as has the EZA_STRICT refusal. Phase 2: the eza texts are explained by ADR-0275, which rewords them for licence reasons. The missing bat tip is KnownDifferences.txt line 169 (BL-826). No record found for find --type.

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; & $b\bat.exe --wrap nevr README.md; & $s view --wrap nevr README.md
```

- Expected: error: invalid value 'nevr' for '--wrap <mode>', the possible values, and tip: a similar value exists: 'never', from both.
- Actual: snip leaves out the tip line.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Partly worded for licence reasons (ADR-0275); look again after archive. Decided by the Snippy Cookbook Author.
