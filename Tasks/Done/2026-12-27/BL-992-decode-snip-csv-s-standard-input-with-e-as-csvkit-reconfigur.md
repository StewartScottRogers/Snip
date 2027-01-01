---
id: BL-992
title: Decode snip csv's standard input with -e, as csvkit reconfigures sys.stdin
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit, Conformance/Csvkit]
requirement: none
created: 2026-12-27
completed: 2026-12-27
---
# BL-992 — Decode snip csv's standard input with -e, as csvkit reconfigures sys.stdin

## Goal

snip csv decodes piped or redirected standard input with `-e`, so `csvcut -e latin-1 < data.csv` gives what csvkit gives.

## Context

Found by BL-989. snip csv takes standard input as text already decoded as UTF-8, so `-e` does nothing there: measured, `snip csv csvcut -e latin-1 -c b < latin.csv` writes U+FFFD for a Latin-1 byte with exit 0, and without `-e` does the same where csvkit 2.2.0 says the file is not "utf-8-sig" encoded and exits 1. csvkit calls `sys.stdin.reconfigure(encoding=...)` (`cli.py` line 276). See `CsvkitInputFile.Open` (ADR-0091) and `Sandbox/upstream-containers` for csvkit. A host may need to hand the command the bytes of standard input.

## Acceptance criteria

- [x] A unit test and a differential case show `-e latin-1` on standard input giving csvkit's output, and bytes that are not in the encoding giving its message and exit 1.

## Notes

- A UTF-8 `StreamReader` is read as its bytes and decoded with `-e` (ADR-0533); text from the .NET API or MCP is taken as it is.
- The sniffing sample peeks those bytes, as csvkit does. Differential: the full csvkit suite in the container passed but for two new cases whose only difference was the warning's install path; they were replaced, and the new class passed 18 of 18.
- Two differences noted in `KnownDifferences.txt`; no tasks filed.

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: cb41f979.
- 2026-12-27: Doing -> Done. snip csv decodes piped standard input with -e (ADR-0533).
