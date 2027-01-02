---
id: BL-1067
title: Accept an error handler after a colon in PYTHONIOENCODING, so snip csv does not fail
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit]
requirement: none
created: 2027-01-02
completed:
---
# BL-1067 — Accept an error handler after a colon in PYTHONIOENCODING, so snip csv does not fail

## Goal

snip csv reads PYTHONIOENCODING as Python does, name[:errors].

## Context

With PYTHONIOENCODING=utf-8:surrogateescape, released snip 0.1.0-preview.11 answers `snip csv csvcut -c two c.csv` with "LookupError: unknown encoding: utf-8:surrogateescape"; with the variable unset it prints the column. Python takes an error handler after the colon. See ADR-0527.

## Acceptance criteria

- [ ] With PYTHONIOENCODING=utf-8:surrogateescape, a csv tool writes what it writes with the variable unset, checked by a unit test.

## Notes

## Log

- 2027-01-02: Created.
