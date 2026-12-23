---
id: BL-304
title: Port csvkit's in2csv xls reader (BIFF8 in an OLE2 compound file) into Snip.Csvkit.In2csv
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/Xls, Original/Csvkit/Snip.Csvkit.In2csv.UnitTests/Xls, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/In2csvBinaryConversion.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/In2csvTool.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitTests/In2csvRunner.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitTests/In2csvBinaryConversionTests.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitTests/In2csvToolTests.cs, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Csvkit.md, Original/Csvkit/Snip.Csvkit.UnitLibrary/CsvkitAiHelp.cs, Documentation/Planning/Decisions/ADR-0223-in2csv-reads-xls-by-hand-as-xlrd-does-with-bounds-on-damaged-files.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-304 — Port csvkit's in2csv xls reader (BIFF8 in an OLE2 compound file) into Snip.Csvkit.In2csv

## Goal

in2csv converts xls files, with -n, --sheet, --write-sheets, --use-sheet-names and --encoding-xls, as csvkit 2.2.0 does through agate-excel 0.4.3's from_xls and xlrd 2.0.2, in place of today's `NotImplementedError: snip csv cannot read xls files yet`.

## Context

Split from BL-155 for size: BL-155 ported xlsx (openpyxl 3.1.5) and dbf (dbfread 2.0.7) into `Snip.Csvkit.In2csv` (ADR-0145) and left xls answering `NotImplementedError` from `In2csvBinaryConversion.RefuseXls`. xlrd 2.0.2's licence is already recorded in Documentation/Product/Upstreams/Csvkit.md (BSD; its David Giffin acknowledgment must be carried in the In2csv CLAUDE.md once its source is translated). Source: agateexcel/table_xls.py, xlrd's compdoc.py (OLE2), book.py, sheet.py, formatting.py and xldate.py. Build the reader by hand in a new `Xls/` folder, BCL only; the table and CSV path (`XlsxTableReader`'s `AgateTable.Create`, `AgateValueCast`) and `--write-sheets` file naming are already there. No Python runs: build the BIFF8 fixture by hand as bytes in a test and pin output from source.

## Acceptance criteria

- [x] Unit tests convert a hand-built xls fixture with two sheets (-n, --sheet, --write-sheets -, --use-sheet-names) and pin the CSV, including dates and numbers as agate-excel's from_xls renders them.
- [x] `--encoding-xls` reaches xlrd's `encoding_override`, with a unit test pinning a BIFF5-era codepage text.
- [x] Snip.Csvkit.In2csv.UnitLibrary meets the coverage and complexity gates.

## Notes

- `Xls/` reads xls files of Excel 5.0 and later (BIFF5, 7 and 8); ADR-0223 holds the design, the bounds on damaged files and what still differs from xlrd. Before Excel 5.0: BL-608. Damaged-file reports that differ: BL-609. A differential test in the suite: BL-610.
- `touches` widened: `CsvkitAiHelp.cs` said xls is not ported, and the decision needed ADR-0223. No task in Doing named either.
- Measured, not only cited: every file the unit tests build (168, with their options) was also run through the real in2csv 2.2.0 in the `snip-upstream-tests` container on 2026-12-22, by a throwaway script. Exit code, standard output and standard error were the same for 155. The other 13 are the differences ADR-0223 lists: 5 files on which in2csv had not ended after 20 seconds and snip ends, 5 from before Excel 5.0, 2 where xlrd prints its tables before the same error, and 1 with a `DIMENSIONS` record after cells. A second set of 191 command lines, the files `--write-sheets` writes included, was the same for 183: 3 differ in the traceback `-v` prints, 4 in the installed path of agate in a warning, and 1 is read through olefile (BL-609).
- `--write-sheets` opens its files through `In2csvTool.CreateFile`, as xlsx does, so `SideEffectGate` refuses it through the MCP server (ADR-0213).
- Quality measured: 100% line, 100% branch, worst complexity 10 for Snip.Csvkit.In2csv.UnitLibrary, before the rebase onto BL-315; afterwards its tests passed and a coverage run showed no uncovered line or branch.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 7301ebec c23139bf 5e23bed6.
- 2026-12-22: Doing -> Done. in2csv reads xls files of Excel 5.0 and later; compared with the real in2csv
