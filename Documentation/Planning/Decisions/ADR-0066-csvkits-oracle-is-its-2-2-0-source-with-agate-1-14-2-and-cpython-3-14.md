# ADR-0066 — csvkit's oracle is its 2.2.0 source, with agate 1.14.2 and CPython 3.14

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-025)

## Context

ADR-0002 makes the pinned upstream release the oracle, measured before any output text is
pinned. csvkit 2.2.0 is a Python package installed with pip, and lanes run no Python
(ADR-0015), so there is no binary to measure. Its licence, MIT, was confirmed at tag 2.2.0
(ADR-0003). csvkit's behaviour depends on more than its own code: agate (`agate>=1.12.0`) does
the CSV reading and writing, type inference, `csvlook`'s table and `csvstat`'s statistics, and
CPython's `argparse` and `csv` modules give the option parsing, help and error text and the CSV
dialect rules. A floating dependency would make the oracle move.

## Decision

Until a csvkit 2.2.0 installation is supplied to `Get-UpstreamBinaries.ps1`, the `snip csv` port
takes its options, message text, output format and exit codes from:

- csvkit's 2.2.0 tag (`csvkit/`, `man/`, `docs/`), read literally;
- agate 1.14.2 (MIT, the newest release satisfying `agate>=1.12.0` on 2026-12-17), and
  agate-excel 0.4.3, agate-dbf 0.2.4 and agate-sql 0.7.3 where a tool reaches them;
- CPython 3.14's `argparse` and `csv` modules, the newest Python csvkit 2.2.0 supports (its
  changelog adds 3.14 support).

The inventory is `Documentation/Product/Upstreams/Csvkit.md`. Differential tests for csvkit are
still written and end Inconclusive until an installation exists.

## Consequences

- csvkit's part tasks can start now; nothing waits on a Python toolchain.
- Output read from source is pinned with a unit test citing the source line, not a measurement.
- A part that reads a further library (openpyxl, xlrd, SQLAlchemy) confirms and records its
  licence and pins its version first.
