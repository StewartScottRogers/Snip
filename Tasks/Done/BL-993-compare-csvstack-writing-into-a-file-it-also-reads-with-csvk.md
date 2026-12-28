---
id: BL-993
title: Compare csvstack writing into a file it also reads with csvkit
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit, Conformance/Csvkit]
requirement: none
created: 2026-12-27
completed: 2026-12-27
---
# BL-993 — Compare csvstack writing into a file it also reads with csvkit

## Goal

snip csv csvstack gives the rows csvkit gives when its output is redirected into one of its input files.

## Context

Snippy reported on 2026-12-27 (Snippy.Snip 0.1.0-preview.4, Windows x64): `snip find -e csv . w1 -X snip csv csvstack > w1/zz.csv`, w1/b.csv holding two rows, leaves zz.csv holding both rows twice. Not yet compared with csvkit, whose Python output is buffered and may therefore still see zz.csv empty. Use the csvkit container (Sandbox/upstream-containers), with a time limit, since such a command can grow a file without end.

## Acceptance criteria

- [x] The Notes give what csvkit does for small and large inputs; snip matches it for ordinary sizes, with a test, or the Notes say why it already does.

## Notes

- csvkit 2.2.0 (container, `csvstack b.csv zz.csv > zz.csv`): while its output fits CPython's 131,072-byte buffer, `zz.csv` still reads empty and the rows come once (up to 131,080 bytes measured). From 135,000 bytes on it reads its own rows back and grows the file until the file-size limit stops it.
- snip csvstack wrote every row at once, so it read them back at any size. It now holds output in `PythonBufferedOutput`, the same size; past it, it reads the file once and ends (`KnownDifferences.txt`).
- Checked with `snip.exe` on a real Windows redirect: the two rows once. No tasks filed.

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 731c865f.
- 2026-12-27: Doing -> Done. snip csv csvstack gives csvkit's rows when redirected into an input.
