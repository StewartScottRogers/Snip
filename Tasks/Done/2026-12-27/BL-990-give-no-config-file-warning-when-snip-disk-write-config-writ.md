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
completed: 2026-12-27
---
# BL-990 — Give no config-file warning when snip disk --write-config writes a file that does not exist yet, unless gdu does

## Goal

snip disk --write-config prints what gdu prints when the file is new.

## Context

Snippy reported this on 2026-12-27 from Snippy.Snip 0.1.0-preview.4 on Windows x64. Measure the pinned program first; where snip copies the upstream, keep it and say so in the Notes. `snip disk --write-config --config-file new.yaml -np shop` writes the file and exits 0, but stderr says `gdu: ignoring the config file: new.yaml: open new.yaml: The system cannot find the file specified.`

## Acceptance criteria

- [x] The Notes give what gdu 6.0.0 prints and writes, a differential case covers it, and snip matches.

## Notes

- 2026-12-27: Measured the pinned gdu 6.0.0 on Windows, in a private home directory.
  `gdu --write-config --config-file new.yaml -np shop` with no `new.yaml` exits 0, prints the listing
  (`        5 B a.txt`), writes on stderr
  `gdu: ignoring the config file: new.yaml: open new.yaml: The system cannot find the file specified.`
  and writes `new.yaml` as `non-interactive: true` and `no-progress: true`. A second run, with the file now there, writes no
  warning. gdu warns of a missing `--config-file` without `--write-config` too. Without `--config-file`, a missing default
  file gives no warning.
- So the warning is gdu's own, and snip keeps it (ADR-0002): no code changed. The differential case is the
  `--config-file new.yaml t` row of `WriteConfig_File_IsWhatGduWrites` in `GduWrittenFileDifferentialTests`, and
  `Run_WriteConfig_WritesTheSettingsAndListsAsGduDoes` pins the warning in a unit test. The `WriteConfig` differential
  cases ran against gdu 6.0.0 on Windows: 14 passed, none skipped.

## Log

- 2026-12-27: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 2a2edbf0.
- 2026-12-27: Doing -> Done. gdu 6.0.0 gives the same warning for a new --config-file, so snip disk keeps it; no code changed.
