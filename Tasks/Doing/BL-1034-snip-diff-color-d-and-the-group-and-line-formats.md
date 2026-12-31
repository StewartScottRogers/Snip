---
id: BL-1034
title: snip diff: --color, -D and the group and line formats
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-1032]
touches: [Original/Diff, Conformance/Diff]
requirement: none
created: 2026-12-30
completed:
---
# BL-1034 — snip diff: --color, -D and the group and line formats

## Goal

`snip diff` takes `--color`, `--palette`, `-D` and the `--GTYPE-group-format` and `--LTYPE-line-format` options as GNU diff does.

## Context

Follows BL-1032 (ADR-0590, ADR-0593; never read diffutils source). `--color=auto` writes escape sequences to a terminal only, an MCP call takes colour from its arguments alone (`UserSettingsGate`), and a format's width fields are bounded.

## Acceptance criteria

- [ ] Differential tests match the pinned `diff` for each of these options on Windows and Linux.

## Notes

## Log

- 2026-12-30: Created.
- 2026-12-30: Backlog -> Doing. Criteria at claim: a70d2b01.
