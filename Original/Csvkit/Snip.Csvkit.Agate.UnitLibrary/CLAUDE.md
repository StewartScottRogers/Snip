# Snip.Csvkit.Agate.UnitLibrary

agate 1.14.2 and the CPython 3.14 modules under it, ported for the csvkit tools behind `snip csv`.
`Csv/` holds agate's `csv_py3.py` (reader, writer, sniffer, line numbers, field size limit) over
CPython's `csv` module (`Modules/_csv.c`, `Lib/csv.py`), and its `DictWriter`. `Types/` holds the data
types and type inference (BL-141). `Table/` holds agate's `Table`, shared by every csvkit tool (BL-286,
ADR-0151): `from_csv` (`AgateCsvTableReader` over `AgateCsvInput`, the file object it reads), `__init__`,
`_fork` and `to_csv` (`AgateTable`), `deduplicate` and `letter_name` (`AgateColumnNames`), `cast` of any
value (`AgateValueCast`), Python's warnings (`AgateWarnings`, `AgateWarningSite`, ADR-0133), `join`
(`AgateTableJoin`, `PythonEqualityKey`), `order_by` (`AgateTableOrdering`, `AgateSortKeyComparer`,
`StableMergeSort`, `PythonStrSorting`) and `print_table` (`AgateTablePrinter`, with Babel 2.17.0's
`format_decimal` in `AgateNumberFormat`). `Aggregations/` holds agate's aggregations (BL-153, ADR-0157): `HasNulls`,
`Count`, `Min`, `Max`, `Sum`, `Mean`, `Percentiles`, `Median`, `Variance`, `StDev`, `MaxLength`, `MaxPrecision`
over `AgateColumnValues`, with `decimal`'s arithmetic (`PythonDecimalArithmetic`) and `timedelta`'s
(`PythonTimeDeltaArithmetic`). A tool keeps only what is its own; never copy these into a tool.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Licences

agate is MIT (see `Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md`). CPython 3.14 is under the
Python Software Foundation License Version 2, confirmed from `LICENSE` at tag v3.14.0 (ADR-0003),
which permits preparing derivative works provided the PSF copyright notice is retained:
"Copyright (c) 2001 Python Software Foundation; All Rights Reserved". Whatever ships this library
carries that notice beside csvkit's and agate's.

`AgateNumberFormat` translates Babel 2.17.0's `babel/numbers.py`, under the **BSD 3-Clause licence**,
confirmed on 2026-12-18 from `LICENSE` at tag v2.17.0: "Copyright (c) 2013-2025 by the Babel Team, see
AUTHORS for more information." Whatever ships this library carries that notice, its three conditions
and its disclaimer.

## Rules

- Translate the source literally: each method cites the CPython or agate function it ports.
- Text is counted in code points, as CPython's `str` counts it; a field size limit is in code points.
- Python values: a field read is a `string`, a `double` (float) or `null` (None); a field written
  that is neither a string nor None is written as Python's `str()` of it.
- Each Python exception keeps its type name (`PythonException.TypeName`) and CPython's exact text.
