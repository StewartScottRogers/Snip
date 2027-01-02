---
id: AF-0046
title: snip disk refuses --enable-profiling, --web and --self-update with exit 2 where gdu runs
auditor: conformance
severity: High
status: deferred
reason: Deliberate difference (ADR-0188) (Snippy Cookbook Author)
key: conformance:disk:--enable-profiling:refused-option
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
# AF-0046 - snip disk refuses --enable-profiling, --web and --self-update with exit 2 where gdu runs

## Summary

High finding from the conformance auditor at `Original/Gdu/Snip.Gdu.UnitLibrary/GduRefusedOptions.cs:34`: snip disk refuses --enable-profiling, --web and --self-update with exit 2 where gdu runs.

## Evidence

Location: `Original/Gdu/Snip.Gdu.UnitLibrary/GduRefusedOptions.cs:34`

Against gdu v6.0.0 (Version: v6.0.0), seed 944196 cases A10, A11, A45, A46, A92 and A96, and 18 further cases at seed 944197. gdu --enable-profiling -n -p src lists the folder and exits 0; snip prints '--enable-profiling is not supported, by design: Snip never touches the network.' and exits 2. --web serves until stopped in gdu, and --self-update asks the network for a new version; snip refuses both the same way. Phase 2: explained by ADR-0188: the web UI, profiling and self-update stay refused because Snip never touches the network.

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; & $b\gdu.exe -n -p --enable-profiling Audit/Tools; "exit $LASTEXITCODE"; & $s disk -n -p --enable-profiling Audit/Tools; "exit $LASTEXITCODE"
```

- Expected: The listing and exit 0, from both.
- Actual: snip disk: --enable-profiling is not supported, by design: Snip never touches the network., exit 2.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Deliberate difference (ADR-0188). Decided by the Snippy Cookbook Author.
