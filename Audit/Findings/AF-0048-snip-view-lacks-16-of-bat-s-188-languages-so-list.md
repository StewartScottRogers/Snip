---
id: AF-0048
title: snip view lacks 16 of bat's 188 languages, so --list-languages and the colours of INI, F#, Fortran, Less and other files differ
auditor: conformance
severity: Medium
status: deferred
reason: Stewart, 2027-01-02: "approve dashboard step 3 and keep those out of Snip"; the 16 languages and DarkNeon stay left out
key: conformance:view:--list-languages:stdout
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
# AF-0048 - snip view lacks 16 of bat's 188 languages, so --list-languages and the colours of INI, F#, Fortran, Less and other files differ

## Summary

Medium finding from the conformance auditor at `Original/Bat/Snip.Bat.Syntax.UnitLibrary`: snip view lacks 16 of bat's 188 languages, so --list-languages and the colours of INI, F#, Fortran, Less and other files differ.

## Evidence

Location: `Original/Bat/Snip.Bat.Syntax.UnitLibrary`

Against bat v0.27.0 (bat 0.27.0 (a1a7917)), seed 944196 cases F12, F18 and F84 and seed 944197 cases X16, X33, X46, X92, X183, X209, X212, X215 and X239, reduced to -L. bat lists 188 languages and snip 172. Missing: ARM Assembly, Authorized Keys, F#, Fortran (Fixed Form, Modern, Namelist), HTML (Jinja2), INI, Jinja2, Known Hosts, Less, Racket, SSH Config, SSHD Config, Todo.txt and Verilog. SystemVerilog also claims .v. view -f of a .fs, .s, .f or authorized_keys file is left plain where bat colours it. Phase 2: explained by ADR-0048: these syntaxes have no licence that allows embedding them. Also KnownDifferences.txt line 3.

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; (& $b\bat.exe -L).Count; (& $s view -L).Count
```

- Expected: 188 from both.
- Actual: bat 188, snip 172.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Stewart, 2027-01-02: "approve dashboard step 3 and keep those out of Snip"; the 16 languages and DarkNeon stay left out (relayed by the Chief of Staff and the Snippy Cookbook Author).
