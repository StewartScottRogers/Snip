---
id: BL-315
title: Share CPython's json encoder and decoder and repr(float) between csvjson and in2csv
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-286]
touches: [Original/Csvkit/Snip.Csvkit.Csvjson.UnitLibrary/Json, Original/Csvkit/Snip.Csvkit.Csvjson.UnitLibrary/Values, Original/Csvkit/Snip.Csvkit.Csvjson.UnitTests, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/Json, Original/Csvkit/Snip.Csvkit.In2csv.UnitTests/Json, Original/Csvkit/Snip.Csvkit.Agate.UnitLibrary, Original/Csvkit/Snip.Csvkit.Agate.UnitTests, Original/Csvkit/Snip.Csvkit.Csvjson.UnitLibrary/CsvjsonTool.cs, Original/Csvkit/Snip.Csvkit.Csvjson.UnitLibrary/Geo, Original/Csvkit/Snip.Csvkit.Csvjson.UnitLibrary/Table, Original/Csvkit/Snip.Csvkit.Csvjson.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary/GeoJson, Documentation/Planning/Decisions/ADR-0224-csvkit-tools-share-one-translation-of-cpython-s-json-and-repr-float-in-snip-csvkit-agate.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-315 — Share CPython's json encoder and decoder and repr(float) between csvjson and in2csv

## Goal

csvjson and in2csv write and read JSON, and write floats, through one translation of CPython 3.14's `json` module and `repr(float)` in a shared csvkit library, instead of a private copy in each.

## Context

Found by BL-286 (ADR-0151), which moved agate's Table into `Snip.Csvkit.Agate`. Left behind, outside agate's Table: csvjson's `Json/PythonJsonEncoder.cs` and `Json/PythonJsonDecoder.cs` and in2csv's `Json/PythonJsonEncoder.cs` and `Json/PythonJsonDecoder.cs` both translate CPython's `Lib/json` and `Modules/_json.c`; `repr(float)` is translated three times (`Snip.Csvkit.Agate.UnitLibrary/Csv/PythonFloat.cs`, csvjson's `Values/PythonFloat.cs`, in2csv's `Json/PythonFloatRepr.cs`). csvjson's `Table/AgateTableJson.cs` (agate's `to_json`) has one user and could move with the encoder. Decide where the json translation lives (`Snip.Csvkit.Agate` holds CPython's `csv` already) and record it in an ADR.

## Acceptance criteria

- [x] One translation of CPython's `json.dumps`/`json.loads` and one of `repr(float)` serve csvjson and in2csv; neither library keeps its own copy.
- [x] Every csvjson and in2csv tool test passes unchanged (same bytes, same exit codes).
- [x] Every changed library is at 100% line and branch coverage, complexity at most 10, CRAP at most 30.

## Notes

- `touches` widened to the callers in csvjson and in2csv (`CsvjsonTool.cs`, `Geo`, `Table`, `GeoJson`), csvjson's `CLAUDE.md` and the ADR; no other task in Doing names them.
- Before merging, the copies were run against each other: 300,000 floats through the three `repr(float)`, and 300,000 generated documents through both `json.loads`, both encoders and the shared ones: 0 differences. csvkit 2.2.0 on CPython 3.14 agreed on 1,017 measured output files but for the install path in a warning and a lone surrogate (BL-601). Decision: ADR-0224.
- csvstat has a further copy of both: BL-600.
- in2csv's `CLAUDE.md` still says its `Json/` holds `json.loads` and `json.dumps`; BL-304 holds that file.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 44f006c1 a8838833 b942a34e.
- 2026-12-22: Doing -> Done. json and repr(float) are translated once, in Snip.Csvkit.Agate (ADR-0224); csvjson and in2csv tool tests pass unedited; quality gates 0 failing members across the 3 libraries
