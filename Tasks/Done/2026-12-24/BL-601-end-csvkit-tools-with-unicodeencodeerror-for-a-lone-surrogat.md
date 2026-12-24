---
id: BL-601
title: End csvkit tools with UnicodeEncodeError for a lone surrogate in the output, as Python does
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.UnitLibrary, Original/Csvkit/Snip.Csvkit.UnitTests]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-601 — End csvkit tools with UnicodeEncodeError for a lone surrogate in the output, as Python does

## Goal

A csvkit tool that writes a lone surrogate ends as csvkit 2.2.0 does: what came before it stays written, `UnicodeEncodeError` goes to standard error, and the exit code is 1.

## Context

Found by BL-315, measured against csvkit 2.2.0 on CPython 3.14.11 in the ADR-0195 container. For the JSON `[{"a":"\ud83d\u0041"}]`, `in2csv -f json -I` exits 1 with `UnicodeEncodeError: 'utf-8' codec can't encode character '\ud83d' in position 0: surrogates not allowed`; snip writes U+FFFD in its place and exits 0. `csvjson --geometry` does the same. The error belongs to the output stream, not to `json`, so every tool that can hold a decoded JSON escape has it; the position counts from the start of the text of the failing `write`.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only damaged JSON text shows it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- `in2csv -f json`, `in2csv -f geojson` and `csvjson --geometry` give csvkit's output, standard error and exit code for a lone surrogate, measured in the container and pinned by tests.
- Every changed library is at 100% line and branch coverage, complexity at most 10, CRAP at most 30.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only damaged JSON text shows it.
