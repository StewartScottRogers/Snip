---
id: BL-304
title: Port csvkit's in2csv xls reader (BIFF8 in an OLE2 compound file) into Snip.Csvkit.In2csv
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/Xls, Original/Csvkit/Snip.Csvkit.In2csv.UnitTests/Xls, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/In2csvBinaryConversion.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/In2csvTool.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitTests/In2csvRunner.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitTests/In2csvBinaryConversionTests.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitTests/In2csvToolTests.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Csvkit.md]
requirement: none
created: 2026-12-18
completed:
---
# BL-304 — Port csvkit's in2csv xls reader (BIFF8 in an OLE2 compound file) into Snip.Csvkit.In2csv

## Goal

in2csv converts xls files, with -n, --sheet, --write-sheets, --use-sheet-names and --encoding-xls, as csvkit 2.2.0 does through agate-excel 0.4.3's from_xls and xlrd 2.0.2, in place of today's `NotImplementedError: snip csv cannot read xls files yet`.

## Context

Split from BL-155 for size: BL-155 ported xlsx (openpyxl 3.1.5) and dbf (dbfread 2.0.7) into `Snip.Csvkit.In2csv` (ADR-0145) and left xls answering `NotImplementedError` from `In2csvBinaryConversion.RefuseXls`. xlrd 2.0.2's licence is already recorded in Documentation/Product/Upstreams/Csvkit.md (BSD; its David Giffin acknowledgment must be carried in the In2csv CLAUDE.md once its source is translated). Source: agateexcel/table_xls.py, xlrd's compdoc.py (OLE2), book.py, sheet.py, formatting.py and xldate.py. Build the reader by hand in a new `Xls/` folder, BCL only; the table and CSV path (`XlsxTableReader`'s `AgateTable.Create`, `AgateValueCast`) and `--write-sheets` file naming are already there. No Python runs: build the BIFF8 fixture by hand as bytes in a test and pin output from source.

## Acceptance criteria

- [ ] Unit tests convert a hand-built xls fixture with two sheets (-n, --sheet, --write-sheets -, --use-sheet-names) and pin the CSV, including dates and numbers as agate-excel's from_xls renders them.
- [ ] `--encoding-xls` reaches xlrd's `encoding_override`, with a unit test pinning a BIFF5-era codepage text.
- [ ] Snip.Csvkit.In2csv.UnitLibrary meets the coverage and complexity gates.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 7301ebec c23139bf 5e23bed6.
