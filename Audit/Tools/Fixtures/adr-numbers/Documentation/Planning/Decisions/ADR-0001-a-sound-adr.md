# ADR-0001: A sound ADR ends with exit 8

Fixture for Find-AdrNumberMismatches.ps1 -SelfTest. Nothing here is real.

## Decision

- The client exits 8 (`SnipExitCodes.BadInput`) on input it cannot read.
- `SnipExitCodes.Unreadable` (7) is not this ADR's, and SnipExitCodes.NotFound (6) neither.
