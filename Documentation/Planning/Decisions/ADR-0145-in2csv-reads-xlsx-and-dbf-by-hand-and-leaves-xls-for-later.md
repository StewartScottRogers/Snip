# ADR-0145: in2csv reads xlsx and dbf by hand, and leaves xls for later

- Status: Accepted
- Date: 2026-12-18
- Decided by Claude under Stewart's delegation (BL-155)

## Context

BL-155 ports in2csv's binary formats into `Snip.Csvkit.In2csv`: xlsx through agate-excel 0.4.3 and
openpyxl 3.1.5, dbf through agate-dbf 0.2.4 and dbfread 2.0.7, and xls through agate-excel and xlrd
2.0.2. Their licences are recorded in `Documentation/Product/Upstreams/Csvkit.md` (ADR-0003). Snip takes
no packages, so every reader is built on the base class library. No csvkit binary runs in a lane
(ADR-0066): every output is pinned from source in a unit test.

## Decision

- **xlsx** is read with `System.IO.Compression` and `System.Xml.Linq`, translating what openpyxl's
  read-only, data-only load reaches: content types, shared strings, the workbook part and its
  relationships, the styles' number formats (dates and durations), and each worksheet's rows, with
  openpyxl's warnings at their source lines. `zipfile`, ElementTree and openpyxl errors keep their
  Python type and message; an XML parse error's message is .NET's, since Expat's text has no BCL
  source.
- **dbf** is read by hand, translating dbfread's header, field descriptors, field parsers and its
  three memo formats. dbfread finds a memo file by a case-insensitive glob; Snip tries the table's
  stem with `.fpt`, `.FPT`, `.dbt` and `.DBT` through the tool's file seam. A record length of 0,
  which loops forever in dbfread, skips one byte per deleted record instead.
- **Standard input** for an Excel format is read once: a `StreamReader`'s underlying bytes, or any
  other reader's text as UTF-8.
- **`--write-sheets` files** are written as UTF-8 with the platform's newline. CPython's text mode
  writes the locale's encoding, which is UTF-8 on Linux and macOS and the ANSI code page on Windows.
- **xls** stays `NotImplementedError: snip csv cannot read xls files yet` (exit 1), as ADR-0127
  set, for `-f xls`, the `.xls` extension and `-n` with xls. Its BIFF8 reader is BL-304.

## Consequences

- `snip csv in2csv book.xlsx`, `--sheet`, `-n`, `--write-sheets`, `--use-sheet-names`,
  `--reset-dimensions` and `snip csv in2csv table.dbf` give csvkit's bytes.
- On Windows, a `--write-sheets` file holding characters outside the ANSI code page is UTF-8 where
  csvkit's would fail or differ.
- BL-304 replaces `In2csvBinaryConversion.RefuseXls` with the xls reader.
