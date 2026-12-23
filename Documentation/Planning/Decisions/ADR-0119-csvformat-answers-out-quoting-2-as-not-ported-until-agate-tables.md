# ADR-0119: csvformat answers --out-quoting 2 as not ported until agate's tables are

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-146)

## Context

csvkit 2.2.0's csvformat (`csvkit/utilities/csvformat.py`, `main`) has two paths. Every
`--out-quoting` but 2 copies the rows from agate's CSV reader to agate's CSV writer, which
`Snip.Csvkit.Agate` already ports. With `-U 2` (`QUOTE_NONNUMERIC`) it instead reads the input
through `agate.Table.from_csv` with `get_column_types()` (an agate `TypeTester` over Number and
Text), so numbers are written unquoted as `Decimal`s. agate's `TypeTester` is BL-209's, which waits
on ten other tasks, and no task ports agate's `Table`.

## Decision

- BL-146 ports csvformat's reader-to-writer path and every option, and `-U 2` answers, after the
  writer is created as in csvkit (so a bad output dialect still ends with its `TypeError`), with
  `csvformat: -U 2 (--out-quoting 2) is not ported to snip yet` on standard error and exit 2, in
  the spirit of `NotYetPorted.Report`: nothing is described as working before it does.
- BL-260 ports the table path over BL-209 and replaces that answer.

## Consequences

`snip csv csvformat -U 2` fails clearly instead of writing CPython's reader-path output, which
would quote numbers read as strings. The other quoting styles (0, 1, 3, 4, 5) work now.

## Outcome

BL-260 (2026-12-22) replaced that answer: `CsvformatNonNumericTable` reads the input through the agate
table ADR-0151 moved into `Snip.Csvkit.Agate`, and `-U 2` writes what csvkit's source says it writes.
