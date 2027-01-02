---
id: AF-0049
title: snip view --list-themes lacks bat's DarkNeon theme
auditor: conformance
severity: Medium
status: deferred
reason: Stewart, 2027-01-02: "approve dashboard step 3 and keep those out of Snip"; the 16 languages and DarkNeon stay left out
key: conformance:view:--list-themes:stdout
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
# AF-0049 - snip view --list-themes lacks bat's DarkNeon theme

## Summary

Medium finding from the conformance auditor at `Original/Bat/Snip.Bat.Themes.UnitLibrary`: snip view --list-themes lacks bat's DarkNeon theme.

## Evidence

Location: `Original/Bat/Snip.Bat.Themes.UnitLibrary`

Against bat v0.27.0 (bat 0.27.0 (a1a7917)), seed 944197 cases X35, X131, X172, X234 and X251, reduced to --list-themes. bat prints 27 themes and snip 26; DarkNeon is missing. Phase 2: explained by ADR-0271: DarkNeon is left out (CC BY-SA 3.0).

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; (& $b\bat.exe --list-themes).Count; (& $s view --list-themes).Count
```

- Expected: 27 from both.
- Actual: bat 27, snip 26.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Stewart, 2027-01-02: "approve dashboard step 3 and keep those out of Snip"; the 16 languages and DarkNeon stay left out (relayed by the Chief of Staff and the Snippy Cookbook Author).
