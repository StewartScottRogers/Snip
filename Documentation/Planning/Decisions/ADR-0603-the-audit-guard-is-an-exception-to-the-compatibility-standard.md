# ADR-0603 — The audit guard is an exception to the compatibility standard

- **Status:** Accepted
- **Date:** 2027-01-01
- **Decided by:** Stewart

## Context

`Standards/Compatibility.md` of ohreallymedia says that one switch turns off all our tools (point 3), and that a guard blocks
only the risky action it protects and lets the user override (point 5). `.claude/hooks/guard-audit-paths.ps1` does neither in
full (BL-1055).

## Decision

Stewart, 2027-01-01, to the Chief of Staff, relayed through the Snippy Cookbook Author on 2027-01-02, exact words: "approve
data-2 and the Snip exception, and do all four merges". The part about Snip, as relayed: "The Snip exception: Snip's audit guard
stays as it is, ignoring the off switch and refusing listed tools in a lane when it cannot read its input, and Snip records that
as an exception to the compatibility standard (BL-1055). Nothing else is excepted."

## Consequences

- The guard is unchanged. It still ignores `tools-off`, and inside a dark factory lane still refuses when it cannot read its input.
- Every other hook and `snip-mcp` meet the switch as ADR-0602 and BL-1054 record.
