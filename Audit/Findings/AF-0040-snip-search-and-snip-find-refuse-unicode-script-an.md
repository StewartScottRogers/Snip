---
id: AF-0040
title: snip search and snip find refuse Unicode script and long-form property classes such as \p{Latin} and \p{gc=Lu}
auditor: conformance
severity: High
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: conformance:search:unicode-properties:refused-option
reproduction: none
task: BL-1105
tasks: BL-1105
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0040 - snip search and snip find refuse Unicode script and long-form property classes such as \p{Latin} and \p{gc=Lu}

## Summary

High finding from the conformance auditor at `Shared/RustRegex/Snip.RustRegex.UnitLibrary/RustEscapes.cs:80`: snip search and snip find refuse Unicode script and long-form property classes such as \p{Latin} and \p{gc=Lu}.

## Evidence

Location: `Shared/RustRegex/Snip.RustRegex.UnitLibrary/RustEscapes.cs:80`

Against ripgrep 16.0.0 (ripgrep 16.0.0 (rev 669cb4c755)) and fd v10.5.2 (fd 10.5.2), hand-written probe. rg accepts \p{Greek}, \p{Han}, \p{Latin}, \p{Cyrillic}, \p{Letter}, \p{Uppercase}, \p{Alphabetic}, \p{White_Space}, \p{Script=Greek}, \p{gc=Lu}, \p{Any}, \p{ASCII}, \p{Emoji}, \p{age=6.0} and others and searches with them (exit 0 or 1). snip search exits 2 with 'Unicode property not found' or a .NET message. fd accepts \p{Greek} and \p{Han} (exit 0) and snip find exits 1. Short general categories such as \p{Lu} match. Phase 2: explained by ADR-0031 for snip find: a braced name .NET does not know, such as \p{Greek}, is refused. No ADR or KnownDifferences.txt line found that says so for snip search.

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; & $b\rg.exe -c '\p{Latin}' global.json; "exit $LASTEXITCODE"; & $s search -c '\p{Latin}' global.json; "exit $LASTEXITCODE"
```

- Expected: A count of matching lines and exit 0, from both.
- Actual: snip: rg: regex parse error: (?:\p{Latin}) ... error: Unicode property not found, exit 2.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
