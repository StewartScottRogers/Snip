---
id: BL-990
title: Give no config-file warning when snip disk --write-config writes a file that does not exist yet, unless gdu does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu, Conformance/Gdu]
requirement: none
created: 2026-12-27
completed:
---
# BL-990 — Give no config-file warning when snip disk --write-config writes a file that does not exist yet, unless gdu does

## Goal

snip disk --write-config prints what gdu prints when the file is new.

## Context

Snippy reported this on 2026-12-27 from Snippy.Snip 0.1.0-preview.4 on Windows x64. Measure the pinned program first; where snip copies the upstream, keep it and say so in the Notes. `snip disk --write-config --config-file new.yaml -np shop` writes the file and exits 0, but stderr says `gdu: ignoring the config file: new.yaml: open new.yaml: The system cannot find the file specified.`

## Acceptance criteria

- [ ] The Notes give what gdu 6.0.0 prints and writes, a differential case covers it, and snip matches.

## Notes

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 2a2edbf0.
