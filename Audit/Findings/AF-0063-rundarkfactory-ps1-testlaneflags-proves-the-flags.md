---
id: AF-0063
title: RunDarkFactory.ps1 -TestLaneFlags 'proves the flags', but without a Z: drive it checks nothing and still exits 0
auditor: truthfulness
severity: High
status: accepted
reason: A defect to fix (Snippy Cookbook Author)
key: truthfulness:RunDarkFactory.ps1:TestLaneFlags:false-help
reproduction: none
task: BL-1113
tasks: BL-1113
found: 2027-01-02
found-at: e2b3543b9b66c2ed6f0f86f6e0e67fe8a099d696
scorecard: 2027-01-02_0938.md
duplicate-of:
closed:
closed-how:
closed-by:
---
# AF-0063 - RunDarkFactory.ps1 -TestLaneFlags 'proves the flags', but without a Z: drive it checks nothing and still exits 0

## Summary

High finding from the truthfulness auditor at `RunDarkFactory.ps1:94`: RunDarkFactory.ps1 -TestLaneFlags 'proves the flags', but without a Z: drive it checks nothing and still exits 0.

## Evidence

Location: `RunDarkFactory.ps1:94`

The help says '-TestLaneFlags proves the flags' (line 94), and the parameter comment says it proves a headless run is launched with the slim lane context. The self-test calls Get-LaneContextArguments 'Z:\repos\Snip.lanes\lane-3' (DarkFactory/TaskRun.ps1:240), and that function runs Join-Path $CheckoutRoot 'CLAUDE.md' (line 84). On this Windows computer, which has no Z: drive, Join-Path raises DriveNotFoundException, then 'You cannot call a method on a null-valued expression'. No PASS or FAIL line is printed and the exit code is 0, so a caller reads success although no check ran. CLAUDE.md (ADR-0291) also forbids writing one computer's path into a file.

## Reproduction

Run from the repository root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File RunDarkFactory.ps1 -TestLaneFlags; "exit $LASTEXITCODE"
```

- Expected: PASS lines for each lane flag on any computer, or a nonzero exit code when the checks could not run.
- Actual: On a computer without a Z: drive: 'Join-Path : Cannot find drive. A drive with the name 'Z' does not exist.' at DarkFactory/TaskRun.ps1:84, then InvokeMethodOnNull, no PASS line, exit 0.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> accepted. A defect to fix. Decided by the Snippy Cookbook Author.
