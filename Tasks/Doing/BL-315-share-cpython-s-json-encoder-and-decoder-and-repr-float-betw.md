---
id: BL-315
title: Share CPython's json encoder and decoder and repr(float) between csvjson and in2csv
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-286]
touches: [Original/Csvkit/Snip.Csvkit.Csvjson.UnitLibrary/Json, Original/Csvkit/Snip.Csvkit.Csvjson.UnitLibrary/Values, Original/Csvkit/Snip.Csvkit.Csvjson.UnitTests, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/Json, Original/Csvkit/Snip.Csvkit.In2csv.UnitTests/Json, Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary, Original/Csvkit/Snip.Csvkit.Agate.UnitTests]
requirement: none
created: 2026-12-18
completed:
---
# BL-315 — Share CPython's json encoder and decoder and repr(float) between csvjson and in2csv

## Goal

csvjson and in2csv write and read JSON, and write floats, through one translation of CPython 3.14's `json` module and `repr(float)` in a shared csvkit library, instead of a private copy in each.

## Context

Found by BL-286 (ADR-0151), which moved agate's Table into `Snip.Csvkit.Agate`. Left behind, outside agate's Table: csvjson's `Json/PythonJsonEncoder.cs` and `Json/PythonJsonDecoder.cs` and in2csv's `Json/PythonJsonEncoder.cs` and `Json/PythonJsonDecoder.cs` both translate CPython's `Lib/json` and `Modules/_json.c`; `repr(float)` is translated three times (`Snip.Csvkit.Agate.UnitLibrary/Csv/PythonFloat.cs`, csvjson's `Values/PythonFloat.cs`, in2csv's `Json/PythonFloatRepr.cs`). csvjson's `Table/AgateTableJson.cs` (agate's `to_json`) has one user and could move with the encoder. Decide where the json translation lives (`Snip.Csvkit.Agate` holds CPython's `csv` already) and record it in an ADR.

## Acceptance criteria

- [ ] One translation of CPython's `json.dumps`/`json.loads` and one of `repr(float)` serve csvjson and in2csv; neither library keeps its own copy.
- [ ] Every csvjson and in2csv tool test passes unchanged (same bytes, same exit codes).
- [ ] Every changed library is at 100% line and branch coverage, complexity at most 10, CRAP at most 30.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 44f006c1 a8838833 b942a34e.
