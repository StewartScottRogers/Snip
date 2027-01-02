---
id: AF-0059
title: snip fuzzy names another bad option than fzf when two are wrong
auditor: conformance
severity: Low
status: deferred
reason: Low difference in a rare case or wording; look again after archive (Snippy Cookbook Author)
key: conformance:fuzzy:option-check-order:stderr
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
# AF-0059 - snip fuzzy names another bad option than fzf when two are wrong

## Summary

Low finding from the conformance auditor at `Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionTable.cs:86`: snip fuzzy names another bad option than fzf when two are wrong.

## Evidence

Location: `Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionTable.cs:86`

Against fzf v0.76.0 (0.76.0 (96b2a980)), seed 944196 case A66 and seed 944197 case X45 (X16 also shows it, through --history). --scroll-off=-1 --header-lines=-1: fzf names the header lines, snip the scroll offset. --scroll-off=-1 -n -: fzf says 'invalid format: -', snip names the scroll offset. --tabstop 0 --scroll-off -1: fzf names the scroll offset, snip the tab stop. snip checks each value where it stands, and fzf checks some only after the whole command line is read. Exit code 2 from both. Phase 2: KnownDifferences.txt line 96 (BL-471) covers this for --history only.

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; 'alpha' | & $b\fzf.exe --scroll-off=-1 --header-lines=-1 -f a; 'alpha' | & $s fuzzy --scroll-off=-1 --header-lines=-1 -f a
```

- Expected: header lines must be a non-negative integer, from both.
- Actual: snip: scroll offset must be a non-negative integer.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Low difference in a rare case or wording; look again after archive. Decided by the Snippy Cookbook Author.
