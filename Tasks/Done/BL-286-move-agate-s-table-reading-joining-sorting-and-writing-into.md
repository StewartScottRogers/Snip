---
id: BL-286
title: Move agate's Table reading, joining, sorting and writing into Snip.Csvkit.Agate, shared by the csvkit tools
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-149, BL-150, BL-151, BL-152, BL-154]
touches: [Original/Csvkit]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-286 — Move agate's Table reading, joining, sorting and writing into Snip.Csvkit.Agate, shared by the csvkit tools

## Goal

Each csvkit tool reads, joins, sorts and writes agate Tables through one copy of that code in `Snip.Csvkit.Agate`, instead of a private copy inside each tool library.

## Context

On 2026-12-18 sub-agents ported csvjoin (BL-149), csvjson (BL-150), csvlook (BL-151), csvsort (BL-152) and in2csv (BL-154) in parallel. Each task touched only its own tool library, so agate's `Table` code (reading with type inference, `join`, `order_by`, `print_table`, CSV/JSON writing) was built inside the tool that needed it. BL-149's Log already notes this for csvjoin, and BL-260 (csvformat `-U 2`) needs the same reading code. agate 1.14.2 is MIT; csvkit 2.2.0 is MIT (licences recorded).

## Acceptance criteria

- [x] `Snip.Csvkit.Agate.UnitLibrary` holds agate's Table reading, joining, sorting and writing once; no csvkit tool library keeps its own copy.
- [x] Every csvkit tool's existing tests pass unchanged (same bytes, same exit codes).
- [x] `Snip.Csvkit.Agate.UnitLibrary` and every changed tool library are at 100% line and branch coverage, complexity at most 10, CRAP at most 30.

## Notes

- Plan and outcome (ADR-0147): agate's Table now lives once in `Snip.Csvkit.Agate.UnitLibrary/Table/` (`AgateTable` with `Create`, `Fork`, `WriteCsv`; `AgateCsvTableReader` over `AgateCsvInput`; `AgateColumnNames`; `AgateValueCast`; `AgateWarnings`/`AgateWarningSite`; `AgateTableJoin`+`PythonEqualityKey`; `AgateTableOrdering`+`AgateSortKeyComparer`+`StableMergeSort`+`PythonStrSorting`; `AgateTablePrinter`+`AgateNumberFormat`+`PythonCodePointText`+`PythonSlice`), and agate's `DictWriter` in `Csv/AgateCsvDictWriter.cs`. `AgateTypeTester.Run` gained an overload over any value type. `CsvReaderArguments.ToTableOptions()` bridges csvkit's reader arguments.
- Deleted copies: csvjoin `AgateTable`, `AgateTableReader`, `AgateTableCsv`, `PythonWarnings`, `PythonWarningSite` (`CsvjoinInput` is now only its file factories); csvsort `AgateTable`, `AgateCsvTable`, `AgateColumnNames`, `AgateSniffSample`, `AgateTableCsvWriter`, `PythonFloatRepr`, `PythonWarning`; csvlook `AgateTable`, `AgateCsvTable`, `AgateCsvTableOptions`, `AgateColumnNames`, `PythonFloatText`, `PythonWarning`; csvjson `Table/AgateTable`, `AgateTableReader`, `AgateCellTypes`, `ColumnNameDeduplicator`, `SniffSample`, `AgateWarning`; in2csv `Table/AgateTable`, `AgateWarnings`, `AgateWarningLocation`, and `AgateValueCast` (its `str()` of JSON, xlsx and dbf values stays as `In2csvValueStr`). csvjson's `to_json` stays in csvjson (one user); the json encoder/decoder and `repr(float)` copies are BL-305.
- Reconciled divergences (no tool test pinned any of them; ADR-0147): `-u 2` floats are typed as agate types them (only Number and Text accept a float) in csvlook and csvjoin too; warnings show once per text, category and site everywhere, and the `-H` filter ignores case; csvjson's stdin sniff sample is no longer cut to one 8,192/65,536-byte peek; a sniff limit past `ssize_t` raises `OverflowError` in every tool.
- Tests: every `*ToolTests.cs`, `*Runner.cs` and in2csv's runner-based `AgateTableTests.cs` is byte-for-byte unchanged and green. Unit tests of moved classes moved to `Snip.Csvkit.Agate.UnitTests/Table` (renamed namespaces); tests of deleted copies were rewritten there against the shared classes (`AgateTableTests`, `AgateCsvTableReaderTests`, `AgateCsvInputTests`, `AgateColumnNamesTests`, `AgateValueCastTests`, `AgateWarningsTests`).

- Verified 2026-12-18: `dotnet build` clean; fast tests green (Agate 1288, Arguments 286, Csvjoin 112, Csvjson 272, Csvlook 85, Csvsort 83, Csvstack 75, In2csv 415, Csvkit 2, Console 7, Composition 2); Measure-CodeQuality over the eight changed libraries: 100% line and branch, 0 failing members; `dotnet format --verify-no-changes` clean for the changed files.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: f411e990 03b00565 88f8b01c.
- 2026-12-18: Doing -> Done. agate's Table reading, join, order_by, print_table and to_csv live once in Snip.Csvkit.Agate; six csvkit tools use it with their tool tests unchanged
