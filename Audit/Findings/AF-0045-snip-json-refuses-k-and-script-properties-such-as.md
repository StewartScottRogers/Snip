---
id: AF-0045
title: snip json refuses \K and script properties such as \p{Greek} in regular expressions that jq accepts
auditor: conformance
severity: High
status: deferred
reason: Deliberate difference (ADR-0147) (Snippy Cookbook Author)
key: conformance:json:regex-syntax:refused-option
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
# AF-0045 - snip json refuses \K and script properties such as \p{Greek} in regular expressions that jq accepts

## Summary

High finding from the conformance auditor at `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqPatternEscapes.cs:146`: snip json refuses \K and script properties such as \p{Greek} in regular expressions that jq accepts.

## Evidence

Location: `Original/Jq/Snip.Jq.Builtins.Strings.UnitLibrary/Oniguruma/JqPatternEscapes.cs:146`

Against jq 1.8.2 (jq-1.8.2), hand-written probe. "abab"|test("a\\Kb") is true with exit 0 in jq; snip fails with 'Regex failure: snip does not support \K', exit 5. test("\\p{Greek}") is false with exit 0 in jq; snip fails with 'invalid character property name {Greek}', exit 5. Phase 2: explained by ADR-0147: \K, \y and \Y are refused with a message naming snip, and script properties are refused as an unknown property.

## Reproduction

Run from the repository root:

```powershell
$s=(Resolve-Path Hosts/Snip/Snip.Console/bin/Release/net10.0/snip.exe).Path; $b="$env:LOCALAPPDATA\Snip\upstream\bin"; $f=[IO.Path]::GetTempFileName(); Set-Content $f '"ab"|test("\\p{Greek}")'; & $b\jq.exe -n -f $f; "exit $LASTEXITCODE"; & $s json -n -f $f; "exit $LASTEXITCODE"
```

- Expected: false and exit 0, from both.
- Actual: snip: jq: error (at <unknown>): Regex failure: invalid character property name {Greek}, exit 5.

## Re-audits

## Log

- 2027-01-02: filed proposed.
- 2027-01-02: proposed -> deferred. Deliberate difference (ADR-0147). Decided by the Snippy Cookbook Author.
