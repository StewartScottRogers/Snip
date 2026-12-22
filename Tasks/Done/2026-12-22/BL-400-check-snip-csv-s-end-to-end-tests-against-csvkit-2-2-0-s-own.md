---
id: BL-400
title: Check snip csv's end-to-end tests against csvkit 2.2.0's own test files
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-156]
touches: [Original/Csvkit/Snip.Csvkit.UnitTests/CsvkitCommandTests.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-400 — Check snip csv's end-to-end tests against csvkit 2.2.0's own test files

## Goal

Every end-to-end expectation in `CsvkitCommandTests` is traced to a line of csvkit 2.2.0's own test files or source, not to memory.

## Context

BL-156 pinned the outputs of all eleven tools on recreated `examples/dummy.csv` and `dummy3.csv` "as far as I recall" csvkit's tests, without re-reading them. CLAUDE.md forbids expected bytes written from memory. csvkit has no binary, so the oracle is csvkit 2.2.0's `tests/` and `examples/` (MIT, already recorded). Fetch them over HTTPS (reading is fine; never run Python).

## Acceptance criteria

- [x] Each test case in `Original/Csvkit/Snip.Csvkit.UnitTests/CsvkitCommandTests.cs` cites the csvkit 2.2.0 test or source line its expected output comes from, and the fixture files match csvkit's `examples/` byte for byte.
- [x] Any expectation that differed from csvkit's is corrected; if snip's output was then wrong, a failing test and a filed task record it (the Log lists both, or says none differed).

## Notes

- Oracle: csvkit 2.2.0 tarball (github.com/wireservice/csvkit, tag 2.2.0, MIT) and agate 1.14.2 tarball (ADR-0066), read over HTTPS; nothing run. `examples/dummy.csv` and `dummy3.csv` matched byte for byte; `test.json` was not a csvkit file.
- Traced to a csvkit test unchanged: csvcut -c 1,3 (test_csvcut.py:21-25), csvcut -n (utils.py:113-119), csvformat -D (test_csvformat.py:44-48), csvgrep (test_csvgrep.py:31-35), csvjson (test_csvjson.py:35-37 plus agate to_json.py:86-93 and number.py:111-115 for the bytes), csvlook (test_csvlook.py:37-43).
- Replaced, because csvkit has no test asserting them: csvclean on dummy.csv -> test_no_header_row on no_header_row.csv; csvjoin -c a dummy.csv dummy.csv -> test_left_short_columns (join_a_short.csv + join_b.csv = join_short.csv); csvsort -c 2 -r dummy3.csv -> test_runs on test_utf8.csv; csvstack dummy.csv dummy.csv -> test_multiple_file_stack (dummy.csv dummy2.csv); in2csv -f json on an invented test.json -> test_convert_json (testjson.json -> testjson_converted.csv); the stdin test now runs test_csvsort.py:90-98 (test_stdin). csvstat --count dummy3.csv kept, cited to csvstat.py:174-180 and the format in test_count_only (its 212 KB fixture is not inlined).
- csvjoin on join_a_short.csv also writes agate's sniff RuntimeWarning on stderr; csvkit's tests ignore agate warnings (utils.py:49), and agate csv_py3.py:149-153 confirms the warning, so snip is right and the case got its own test asserting both streams.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: fbda0d0e ec458674.
- 2026-12-18: Every case in CsvkitCommandTests now cites its csvkit 2.2.0 test or source line (snip's own dispatcher, ai-help and not-yet-ported tests are marked as snip's own); fixtures are csvkit's examples/ files byte for byte. Six invented expectations were replaced by csvkit's own tests (see Notes). None differed from snip's output: no failing test and no task filed. 38 tests green.
- 2026-12-18: Doing -> Done. Every CsvkitCommandTests case cites csvkit 2.2.0's tests or source; fixtures match examples/; snip matched every one.
