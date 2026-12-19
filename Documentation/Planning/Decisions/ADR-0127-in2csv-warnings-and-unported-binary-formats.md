# ADR-0127: in2csv writes agate's warnings with site-packages paths and refuses its binary formats until they are ported

- Status: Accepted
- Date: 2026-12-18
- Decided by Claude under Stewart's delegation (BL-154)

## Context

BL-154 ports csvkit 2.2.0's in2csv for its text formats (csv, fixed, json, ndjson, geojson) into
`Snip.Csvkit.In2csv`, translated from `csvkit/utilities/in2csv.py`, `csvkit/convert/` and agate
1.14.2's `Table`, with CPython 3.14's `json` scanner (`Modules/_json.c`). No csvkit binary runs in a
lane (ADR-0066), so every output is pinned from source.

Two corners have no single upstream answer:

1. agate warns through Python's `warnings` module: a failed dialect sniff (`RuntimeWarning`), an
   unnamed or duplicate column (`UnnamedColumnWarning`, `DuplicateColumnWarning`) and missing column
   names (`RuntimeWarning`). Python writes each as `<file>:<line>: <Category>: <message>` and the
   stripped source line, where `<file>` is the absolute path of agate's module in the installation,
   which differs from machine to machine.
2. The xls, xlsx and dbf formats need workbook and dBASE readers that BL-155 ports.

## Decision

- **Warnings.** Each warning is written once per text and location, as Python's `default` action
  shows it, with `<file>` as agate's module path inside `site-packages` (`agate/utils.py`,
  `agate/table/from_csv.py`, `agate/table/from_object.py`), the line agate's `stacklevel=2` names in
  agate 1.14.2, and that line's text. csvkit's filter of `Column names not specified` under `-H` is
  kept.
- **Binary formats.** Until BL-155 lands, `-f xls`, `-f xlsx`, `-f dbf` (or those extensions), and
  `-n` with an Excel format, end with `NotImplementedError: snip csv cannot read <format> files yet`
  and exit 1, the wording `CsvkitInputFile` already uses for `.bz2` and `.xz`.

## Consequences

- A script comparing in2csv's standard error byte for byte sees the same text as csvkit's except
  for the installation prefix of the module path.
- BL-155 replaces the `NotImplementedError` branch in `In2csvTool.ConvertFormat` with the readers.
