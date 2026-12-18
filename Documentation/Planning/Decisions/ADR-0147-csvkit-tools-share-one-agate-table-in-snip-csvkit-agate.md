# ADR-0147: csvkit tools share one agate Table in Snip.Csvkit.Agate

- Status: Accepted
- Date: 2026-12-18
- Decided by Claude under Stewart's delegation (BL-286)

## Context

csvjoin (BL-149), csvjson (BL-150), csvlook (BL-151), csvsort (BL-152) and in2csv (BL-154/155) were
ported in parallel, each touching only its own library, so each built a private copy of agate 1.14.2's
`Table`: `from_csv` (skip lines, the sniffing sample, the dialect merge, header, row limit),
`Table.__init__` (`deduplicate`, letter names, `TypeTester`, padding and casting), `to_csv`, and
Python's warnings. csvjoin alone had `join`, csvsort `order_by`, csvlook `print_table` and Babel's
number formatting, and csvstack agate's `DictWriter`. The copies had drifted apart in a few places
no tool's tests pinned.

## Decision

1. **One copy, in `Snip.Csvkit.Agate.UnitLibrary/Table/`** (and `DictWriter` in `Csv/`): `AgateTable`
   (`__init__`, `_fork`, `to_csv`), `AgateCsvTableReader` (`from_csv`) over `AgateCsvInput` (the file
   object it reads), `AgateColumnNames`, `AgateValueCast`, `AgateWarnings` and `AgateWarningSite`,
   `AgateTableJoin`, `AgateTableOrdering`, `AgateTablePrinter` and `AgateNumberFormat`. A tool library
   references it (same upstream, ADR-0004) and keeps only what is the tool's own: csvjoin's lazily
   opened and shared inputs, csvjson's `to_json` and GeoJSON, in2csv's `str()` of JSON, workbook and
   dBASE values (`In2csvValueStr`), which it hands to `AgateValueCast`.
2. **Where the copies differed, every tool now does what agate does**, since no tool's tests chose
   otherwise:
   - A float from a `-u 2` reader is tested and cast as agate's types take a value that is not a
     string (only `Number` and `Text` accept it), not through its `repr` text (csvlook's and csvjoin's
     copies, ADR-0140 decision 4). The two differ only for a column that mixes unquoted numbers with
     quoted text some other type accepts.
   - Every warning is shown once per text, category and site (CPython's default action), and the
     `-H` filter matches `Column names not specified` without regard to case, as `filterwarnings`
     does. csvsort's, csvlook's and csvjson's copies wrote every warning; no single table repeats one.
   - Standard input's sniffing sample after `-K` is everything after the 8,192-byte chunks the skipped
     lines took (csvjoin's, csvsort's and csvlook's model); csvjson's copy also cut it to one 8,192-byte
     or 65,536-byte `peek`, which matters only for a sniff limit above 8,192 characters.
   - A sniff limit past a C `ssize_t` raises `OverflowError: Python int too large to convert to C
     ssize_t` in every tool (csvjoin's copy), as `f.read(n)` and `peek(n)` do.
   - in2csv keeps sniffing the lines after csvkit's own `skip_lines`, as a file, as before.

## Consequences

- A fix to agate's `Table` is made once and reaches every csvkit tool; BL-260 (csvformat `-U 2`) and
  csvstat can read tables without a new copy.
- Each tool's tool-level tests (`*ToolTests`, the runners, in2csv's `AgateTableTests`) pass unchanged;
  the unit tests of the moved code moved to `Snip.Csvkit.Agate.UnitTests`.
