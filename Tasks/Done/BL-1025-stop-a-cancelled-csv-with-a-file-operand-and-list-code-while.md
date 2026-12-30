---
id: BL-1025
title: Stop a cancelled csv with a file operand, and list --code, while they run
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Csvkit, Original/Eza]
requirement: none
created: 2026-12-29
completed: 2026-12-29
---
# BL-1025 — Stop a cancelled csv with a file operand, and list --code, while they run

## Goal

A cancelled `csv` run over a file, and a cancelled `list --code`, end soon after the token is cancelled.

## Context

Left by BL-1023 (ADR-0587): both now throw `OperationCanceledException`, but only after finishing their work, so a time limit
does not hold for them (Snippy's report of 2026-12-29). Writes of files must still not be given the token.

## Acceptance criteria

- [x] A test cancels a `csv` tool while it reads a file operand, and the run ends without reading the rest of the file.
- [x] A test cancels `list --code` while it works, and the run ends without finishing that work.
- [x] A cancelled command leaves no file half written.
- [x] An ADR or ADR-0587 says what the code does, and the build and fast tests pass.

## Notes

Done as ADR-0589. A cancelled csvsql or sql2csv also saves no database file now that a cancel can come between a CREATE TABLE and the commit.

## Log

- 2026-12-29: Created.
- 2026-12-29: Backlog -> Doing. Criteria at claim: 9e6ea0b2 180778d4 7771c719 6ca67eb4.
- 2026-12-29: Doing -> Done. A cancelled csv stops at its next read of a file and saves no database; list --code stops at its next file or line (ADR-0589).
