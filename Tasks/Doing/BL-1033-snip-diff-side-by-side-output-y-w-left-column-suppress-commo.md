---
id: BL-1033
title: snip diff: side by side output (-y, -W, --left-column, --suppress-common-lines)
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-1032]
touches: [Original/Diff, Conformance/Diff]
requirement: none
created: 2026-12-30
completed:
---
# BL-1033 — snip diff: side by side output (-y, -W, --left-column, --suppress-common-lines)

## Goal

`snip diff -y` writes GNU diff's side by side columns, with `-W`, `--left-column`, `--suppress-common-lines`, `--tabsize` and `-t`.

## Context

Follows BL-1032 (ADR-0590, ADR-0593; never read diffutils source). `LineWriter` already counts the columns a line takes.

## Acceptance criteria

- [ ] Differential tests match the pinned `diff` for each of these options on Windows and Linux.

## Notes

## Log

- 2026-12-30: Created.
- 2026-12-30: Backlog -> Doing. Criteria at claim: a70d2b01.
