# ADR-0002: The client ends with exit 8 on an unsupported version

Fixture for Find-AdrNumberMismatches.ps1 -SelfTest. Nothing here is real.

## Decision

- An unsupported version ends the run: the client exits 9 (`SnipExitCodes.BadInput`).
- A missing capability exits 8.
