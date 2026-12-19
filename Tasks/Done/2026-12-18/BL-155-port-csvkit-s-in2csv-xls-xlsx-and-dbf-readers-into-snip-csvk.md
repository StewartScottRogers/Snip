---
id: BL-155
title: Port csvkit's in2csv xls, xlsx and dbf readers into Snip.Csvkit.In2csv
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-154]
touches: [Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary, Original/Csvkit/Snip.Csvkit.In2csv.UnitTests, Documentation/Product/Upstreams/Csvkit.md]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-155 — Port csvkit's in2csv xls, xlsx and dbf readers into Snip.Csvkit.In2csv

## Goal

in2csv converts xls, xlsx and dbf files with -n/--names, --sheet, --write-sheets, --use-sheet-names, --reset-dimensions and --encoding-xls as csvkit 2.2.0 does, with hand-built BCL readers (System.IO.Compression and System.Xml for xlsx; the BIFF8 compound file for xls; dBASE for dbf).

## Context

Oracle and licence: ADR-0066 (csvkit 2.2.0 source, agate 1.14.2, CPython 3.14), ADR-0067 (snip csv <tool>), ADR-0004 (one project per csvkit tool). Inventory: Documentation/Product/Upstreams/Csvkit.md. csvkit and agate are MIT: the port may read and translate their source (Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md). No csvkit binary exists to measure, so output is pinned from source with a unit test citing the source line. Filed by BL-025. Source: csvkit/utilities/in2csv.py, agate-excel 0.4.3 (agateexcel/table_xls.py, table_xlsx.py) and agate-dbf 0.2.4. Before reading openpyxl, xlrd or dbfread source, confirm and record their licences at a pinned version (ADR-0003) in Documentation/Product/Upstreams/Csvkit.md's Licence section. No package: the readers are built by hand.

## Acceptance criteria

- [x] Unit tests convert an xlsx fixture with two sheets (--sheet, -n, --write-sheets -, --use-sheet-names) and pin the CSV, including dates and numbers as agate-excel renders them.
- [x] Unit tests convert a dbf fixture and pin the CSV (the xls reader is BL-304).
- [x] The licences of every library read are recorded in Documentation/Product/Upstreams/Csvkit.md.
- [x] Snip.Csvkit.In2csv.UnitLibrary meets the coverage and complexity gates.

## Notes

- Split for size. Delivered: xlsx (openpyxl's read-only loader by hand on System.IO.Compression and System.Xml.Linq) and dbf (dbfread by hand, with .fpt/.dbt memo files), with -n, --sheet, --write-sheets, --use-sheet-names and --reset-dimensions (ADR-0145). Left: xls, which still ends in `NotImplementedError: snip csv cannot read xls files yet` (exit 1), filed as BL-304 with --encoding-xls. Criterion 2 stays unticked because of its xls half; its dbf half is met by `In2csvBinaryConversionTests` and `DbfTableTests`.
- Licences confirmed before reading any source: agate-excel 0.4.3, agate-dbf 0.2.4, openpyxl 3.1.5, dbfread 2.0.7 (MIT) and xlrd 2.0.2 (BSD, LICENSE only; its source is BL-304's).
- Coverage: Measure-CodeQuality.ps1 -Library Snip.Csvkit.In2csv.UnitLibrary gives 100% line, 100% branch, 0 failing members, worst CRAP 10.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 949e847f c45f938c 94b006d0 5e23bed6.
- 2026-12-18: Doing -> Deferred. Split for size: xlsx and dbf readers delivered and gated (ADR-0145); the xls reader is BL-304, so the xls half of criterion 2 stays open
- 2026-12-18: Deferred -> Backlog. Decided by Claude under Stewart's delegation: xls split out to BL-304, so criterion 2 now covers dbf only; xlsx and dbf are delivered
- 2026-12-18: Backlog -> Doing. Criteria at claim: 949e847f 45dd9a00 94b006d0 5e23bed6.
- 2026-12-18: Claude (coordinator): xls moved to BL-304 so BL-156 is not held behind it; criterion 2 reworded to dbf, which In2csvBinaryConversionTests pins (people.dbf -> NAME,AGE,BORN,PAID,RATE / Alice,30,1990-01-15,True,1.5).
- 2026-12-18: Doing -> Done. xlsx and dbf readers delivered; xls is BL-304
