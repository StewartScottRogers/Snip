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

## Log

- 2026-12-28: Created.
- 2026-12-28: Backlog -> Doing. Criteria at claim: c94bf0db.
