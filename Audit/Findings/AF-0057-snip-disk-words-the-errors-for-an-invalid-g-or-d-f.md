---
id: AF-0057
title: snip disk words the errors for an invalid -G or -D file name differently and shows a full path
auditor: conformance
severity: Low
status: deferred
reason: Low difference in a rare case or wording; look again after archive (Snippy Cookbook Author)
key: conformance:disk:invalid-file-name:stderr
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
# AF-0057 - snip disk words the errors for an invalid -G or -D file name differently and shows a full path

## Summary

Low finding from the conformance auditor at `Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Filters/IgnoreFileLines.cs`: snip disk words the errors for an invalid -G or -D file name differently and shows a full path.

## Evidence

Location: `Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Filters/IgnoreFileLines.cs`

Against gdu v6.0.0 (Version: v6.0.0), seed 944197 cases X193, X211 (-G) and X276 (-D). For -G *.txt snip appends .NET's path to gdu's text: 'Error: open *.txt: The filename, directory name, or volume label syntax is incorrect. : 'C:\...\*.txt'.'. For -D *.txt gdu says 'Error: checking the database: CreateFile *.txt: The filename, directory name, or volume label syntax is incorrect.' and snip 'Error: creating sqlite analyzer: unable to open database file (14)' (ScanDatabase.cs:84). Exit codes match. Phase 2: no ADR or KnownDifferences.txt line found.

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; & $b\gdu.exe -n -p -G '*.txt' Audit/Tools; & $s disk -n -p -G '*.txt' Audit/Tools
```

- Expected: Error: open *.txt: The filename, directory name, or volume label syntax is incorrect., from both.
- Actual: snip adds " : '<full path>\*.txt'." to the line.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Low difference in a rare case or wording; look again after archive. Decided by the Snippy Cookbook Author.
