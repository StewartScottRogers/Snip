---
id: BL-1105
title: Fix AF-0040: snip search and snip find refuse Unicode script and long-form property classes such as \p{Latin} and \p{gc=Lu}
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Shared/RustRegex/Snip.RustRegex.UnitLibrary/RustEscapes.cs]
requirement: none
created: 2027-01-02
completed:
---
# BL-1105 — Fix AF-0040: snip search and snip find refuse Unicode script and long-form property classes such as \p{Latin} and \p{gc=Lu}

## Goal

The defect the audit office reported as AF-0040 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0040 (High, conformance auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `Shared/RustRegex/Snip.RustRegex.UnitLibrary/RustEscapes.cs:80`

Location: `Shared/RustRegex/Snip.RustRegex.UnitLibrary/RustEscapes.cs:80`

Against ripgrep 16.0.0 (ripgrep 16.0.0 (rev 669cb4c755)) and fd v10.5.2 (fd 10.5.2), hand-written probe. rg accepts \p{Greek}, \p{Han}, \p{Latin}, \p{Cyrillic}, \p{Letter}, \p{Uppercase}, \p{Alphabetic}, \p{White_Space}, \p{Script=Greek}, \p{gc=Lu}, \p{Any}, \p{ASCII}, \p{Emoji}, \p{age=6.0} and others and searches with them (exit 0 or 1). snip search exits 2 with 'Unicode property not found' or a .NET message. fd accepts \p{Greek} and \p{Han} (exit 0) and snip find exits 1. Short general categories such as \p{Lu} match. Phase 2: explained by ADR-0031 for snip find: a braced name .NET does not know, such as \p{Greek}, is refused. No ADR or KnownDifferences.txt line found that says so for snip search.

Reproduction, from the finding:

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; & $b\rg.exe -c '\p{Latin}' global.json; "exit $LASTEXITCODE"; & $s search -c '\p{Latin}' global.json; "exit $LASTEXITCODE"
```

- Expected: A count of matching lines and exit 0, from both.
- Actual: snip: rg: regex parse error: (?:\p{Latin}) ... error: Unicode property not found, exit 2.

The finding closes only when a later re-audit by the conformance auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
