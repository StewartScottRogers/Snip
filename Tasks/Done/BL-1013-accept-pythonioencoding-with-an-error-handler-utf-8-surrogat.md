---
id: BL-1013
title: Read PYTHONIOENCODING with an error handler (utf-8:surrogateescape) in snip csv as csvkit does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit]
requirement: none
created: 2026-12-28
completed: 2026-12-29
---
# BL-1013 — Accept PYTHONIOENCODING with an error handler (utf-8:surrogateescape) in snip csv, as Python does

## Goal

`snip csv` reads `PYTHONIOENCODING` values of the form `encoding:errors` as csvkit does.

## Context

Found checking `preview.6`: with `PYTHONIOENCODING=utf-8:surrogateescape`, `snip csv csvcut -c a file.csv` exits 1 with `LookupError: unknown encoding: utf-8:surrogateescape`; unset, it works. Python splits the value at the colon.

## Acceptance criteria

- [x] Unit tests in `Snip.Csvkit.UnitTests` pin, for every row of the measured table in Notes, that `snip csv` gives what csvkit 2.2.0 gives: exit code, message and rows.

## Notes

The task's premise does not hold: **csvkit 2.2.0 fails on `utf-8:surrogateescape` too**, with the same message, so snip
keeps it (ADR-0002, ADR-0527, BL-989, already reported to Snippy).

Criterion reworded on 2026-12-29 (coordinator's decision: snip does not depart from csvkit). It read "A unit test reads a
file with `PYTHONIOENCODING=utf-8:surrogateescape` set and gets the rows, with the error handler treated as Python treats
it or the difference recorded", which snip could only meet by departing from csvkit.

Measured again on 2026-12-28, csvkit 2.2.0 under CPython 3.14.11 in a container, `csvcut -c a file.csv`:

| `PYTHONIOENCODING` | Python's own streams | csvkit |
|---|---|---|
| `utf-8:surrogateescape` | utf-8, surrogateescape | `LookupError: unknown encoding: utf-8:surrogateescape` |
| `utf-8:` | utf-8, strict | reads the rows |
| `:replace` | utf-8, replace | `LookupError: unknown encoding: :replace` |
| empty | utf-8, surrogateescape | `LookupError: unknown encoding: ` |
| `utf-8:bogus` | starts (utf-8, bogus) | `LookupError: unknown encoding: utf-8:bogus` |
| `bogus`, `bogus:strict` | cannot start | cannot start: `LookupError: unknown encoding: bogus` |

csvkit's `cli.py` line 207 takes the whole value as `-e`'s default; `-e utf-8` reads the file in both programs.

Fixed beside it: two tests in `Snip.Csvkit.UnitTests` read the real environment and failed with this value set.

Checked on 2026-12-29: the built `snip` on Windows gives the table's csvkit column for every value (`bogus` as the
`LookupError` line alone, a difference already in `KnownDifferences.txt`), so no product code changed. The rows are
pinned by three tests in `CsvkitCommandTests`: `Run_IoEncodingThatIsNoCodecName_IsLookupErrorForFileAndStandardInput`,
`Run_IoEncodingNamingACodec_DecodesWithIt` (now also from standard input) and
`Run_IoEncodingThatPythonDoesNotKnow_StopsEveryTool`. csvkit was not measured again.

## Log

- 2026-12-28: Created.
- 2026-12-28: Backlog -> Doing. Criteria at claim: c94bf0db.
- 2026-12-28: Doing -> Blocked. Criterion cannot be met: csvkit 2.2.0 refuses utf-8:surrogateescape too, and snip keeps its behaviour (ADR-0527). Whoever filed it can close it, or rewrite it to depart from csvkit.
- 2026-12-28: Blocked -> Deferred. Not a fault: csvkit 2.2.0 fails on the same value with the same LookupError (measured), so snip stays as it is
- 2026-12-29: Deferred -> Backlog. Stewart asked for the deferred tasks to go back to the backlog.
- 2026-12-29: Backlog -> Doing. Criteria at claim: c94bf0db.
- 2026-12-29: Doing -> Backlog. Rewording the criterion, as the task-board skill requires: it asked for rows for utf-8:surrogateescape, which csvkit 2.2.0 refuses, and snip does not depart from csvkit (ADR-0002, ADR-0527; coordinator's decision).
- 2026-12-29: Backlog -> Doing. Criteria at claim: adceedd0.
- 2026-12-29: Doing -> Done. snip csv reads PYTHONIOENCODING as csvkit 2.2.0 does for every measured value, pinned by unit tests; no product change.
