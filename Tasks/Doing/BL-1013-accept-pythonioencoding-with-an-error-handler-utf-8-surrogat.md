---
id: BL-1013
title: Accept PYTHONIOENCODING with an error handler (utf-8:surrogateescape) in snip csv, as Python does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit]
requirement: none
created: 2026-12-28
completed:
---
# BL-1013 — Accept PYTHONIOENCODING with an error handler (utf-8:surrogateescape) in snip csv, as Python does

## Goal

`snip csv` reads `PYTHONIOENCODING` values of the form `encoding:errors` as csvkit does.

## Context

Found checking `preview.6`: with `PYTHONIOENCODING=utf-8:surrogateescape`, `snip csv csvcut -c a file.csv` exits 1 with `LookupError: unknown encoding: utf-8:surrogateescape`; unset, it works. Python splits the value at the colon.

## Acceptance criteria

- [ ] A unit test reads a file with `PYTHONIOENCODING=utf-8:surrogateescape` set and gets the rows, with the error handler treated as Python treats it or the difference recorded.

## Notes

The task's premise does not hold: **csvkit 2.2.0 fails on this value too**, with the same message, so snip keeps it
(ADR-0527, BL-989, already reported to Snippy). The criterion asks for rows, which snip could only give by departing
from csvkit (ADR-0002), so it is left unticked and nothing in `snip csv` changed.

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

## Log

- 2026-12-28: Created.
- 2026-12-28: Backlog -> Doing. Criteria at claim: c94bf0db.
- 2026-12-28: Doing -> Blocked. Criterion cannot be met: csvkit 2.2.0 refuses utf-8:surrogateescape too, and snip keeps its behaviour (ADR-0527). Whoever filed it can close it, or rewrite it to depart from csvkit.
- 2026-12-28: Blocked -> Deferred. Not a fault: csvkit 2.2.0 fails on the same value with the same LookupError (measured), so snip stays as it is
- 2026-12-29: Deferred -> Backlog. Stewart asked for the deferred tasks to go back to the backlog.
- 2026-12-29: Backlog -> Doing. Criteria at claim: c94bf0db.
