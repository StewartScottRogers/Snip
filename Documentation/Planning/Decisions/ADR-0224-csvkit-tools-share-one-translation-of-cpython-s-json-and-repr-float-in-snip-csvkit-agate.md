# ADR-0224: csvkit tools share one translation of CPython's json and repr(float), in Snip.Csvkit.Agate

- Status: Accepted
- Date: 2026-12-22
- Decided by Claude under Stewart's delegation (BL-315)

## Context

ADR-0151 moved agate's `Table` into `Snip.Csvkit.Agate` but left CPython's `json` translated twice, once in
csvjson and once in in2csv, and `repr(float)` three times: in agate's `Csv/`, in csvjson and in in2csv.

Before merging, the copies were compared with each other and with csvkit 2.2.0 on CPython 3.14 (the image of
ADR-0195):

- The three `repr(float)` agreed on 300,000 floats, and the two `json.loads` on 300,000 generated documents
  (90,946 of them valid): same value or same exception type and text.
- On 54 fixture documents and nine whole-file cases given to in2csv (`-f json`, `-f geojson`) and csvjson (`--geometry`, `-k`), snip
  differed from csvkit only in the install path before `agate/` in a warning, which is known, and in a lone
  surrogate, which Python refuses to write as UTF-8 (`UnicodeEncodeError`). That is the output stream's work,
  not `json`'s, and both tools had it: BL-589.

So no copy was wrong where another was right. They differed only in what they were asked for: in2csv reads
real numbers as `Decimal` for `from_json` and calls `json.dumps` with `ensure_ascii`; csvjson gives `json.loads`
values that are not strings, and `json.dump` an indent, `ensure_ascii=False` and a `default`.

## Decision

1. **`json` lives in `Snip.Csvkit.Agate.UnitLibrary/Json/`**, beside CPython's `csv` in `Csv/`: every csvkit
   tool already references that library, so a library of its own would add two projects and no parallelism.
   `PythonJsonDecoder.Loads` takes `floatsAsDecimals` (`parse_float=Decimal`). `PythonJsonEncoder` takes Python's
   `indent`, `ensure_ascii` and `default`; `PythonJsonEncoder.Dumps` is `json.dumps` with its defaults.
2. **One `PythonDict`** is both `dict` and `OrderedDict`, which keep keys in the same order. Only the type's name
   differs, and in2csv's `PythonValues.TypeName` answers `collections.OrderedDict`, since in2csv passes
   `object_pairs_hook=OrderedDict`. `PythonTypeNames` holds the names both tools share.
3. **`repr(float)` is agate's `Csv/PythonFloat`**, now public, as `CodePoints` is.
4. **What belongs to a tool stays in it**: csvkit's `default_str_decimal` is csvjson's `CsvkitJsonDefault`, and
   agate's `to_json` stays csvjson's `AgateTableJson`, since csvjson is its only user.

## Consequences

- A fix to `json` or `repr(float)` reaches both tools at once. No output byte or exit code changed.
- csvstat still writes `--json` and `repr(float)` with its own code: BL-588.
