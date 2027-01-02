---
id: BL-1113
title: Fix AF-0063: RunDarkFactory.ps1 -TestLaneFlags 'proves the flags', but without a Z: drive it checks nothing and still exits 0
priority: High
assignee: Claude
pipeline: docs
depends-on: []
touches: [RunDarkFactory.ps1]
requirement: none
created: 2027-01-02
completed:
---
# BL-1113 — Fix AF-0063: RunDarkFactory.ps1 -TestLaneFlags 'proves the flags', but without a Z: drive it checks nothing and still exits 0

## Goal

The defect the audit office reported as AF-0063 is fixed: its reproduction no longer reproduces, so a re-audit can close the finding.

## Context

Filed from audit finding AF-0063 (High, truthfulness auditor), which Stewart accepted. The finding's file is on the audit office's paths, which a dark factory lane may not read or run; everything this task needs is below.

Location: `RunDarkFactory.ps1:94`

Location: `RunDarkFactory.ps1:94`

The help says '-TestLaneFlags proves the flags' (line 94), and the parameter comment says it proves a headless run is launched with the slim lane context. The self-test calls Get-LaneContextArguments 'Z:\repos\Snip.lanes\lane-3' (DarkFactory/TaskRun.ps1:240), and that function runs Join-Path $CheckoutRoot 'CLAUDE.md' (line 84). On this Windows computer, which has no Z: drive, Join-Path raises DriveNotFoundException, then 'You cannot call a method on a null-valued expression'. No PASS or FAIL line is printed and the exit code is 0, so a caller reads success although no check ran. CLAUDE.md (ADR-0291) also forbids writing one computer's path into a file.

Reproduction, from the finding:

Run from the repository root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File RunDarkFactory.ps1 -TestLaneFlags; "exit $LASTEXITCODE"
```

- Expected: PASS lines for each lane flag on any computer, or a nonzero exit code when the checks could not run.
- Actual: On a computer without a Z: drive: 'Join-Path : Cannot find drive. A drive with the name 'Z' does not exist.' at DarkFactory/TaskRun.ps1:84, then InvokeMethodOnNull, no PASS line, exit 0.

The finding closes only when a later re-audit by the truthfulness auditor confirms the fix, never because this task reaches Done.

## Acceptance criteria

- [ ] The finding's reproduction, run from the repository root, gives the expected result, not the actual one it recorded.
- [ ] `dotnet build` and the fast tests (`dotnet test --filter "TestCategory!=Integration"`) pass.

## Notes

## Log

- 2027-01-02: Created.
