---
id: BL-1033
title: snip diff: side by side output (-y, -W, --left-column, --suppress-common-lines)
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-1032]
touches: [Original/Diff, Conformance/Diff, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions, README.md]
requirement: none
created: 2026-12-30
completed: 2026-12-30
---
# BL-1033 — snip diff: side by side output (-y, -W, --left-column, --suppress-common-lines)

## Goal

`snip diff -y` writes GNU diff's side by side columns, with `-W`, `--left-column`, `--suppress-common-lines`, `--tabsize` and `-t`.

## Context

Follows BL-1032 (ADR-0590, ADR-0593; never read diffutils source). `LineWriter` already counts the columns a line takes.

## Acceptance criteria

- [x] Differential tests match the pinned `diff` for each of these options on Windows and Linux.

## Notes

Done as ADR-0594. `touches` widened for the ADR, the difference lines and the README; no task in Doing named them. Also fixed on the
spot: `-t` in a UTF-8 locale gave a byte that is not UTF-8 no column, and `-E` with a huge `--tabsize` built a huge string.
The differential tests passed on Windows x64 and Linux x64 (325 of 325 each).

## Log

- 2026-12-30: Created.
- 2026-12-30: Backlog -> Doing. Criteria at claim: a70d2b01.
- 2026-12-30: Doing -> Done. snip diff -y, -W, --left-column and --suppress-common-lines match the pinned diff on Windows and Linux (ADR-0594).
