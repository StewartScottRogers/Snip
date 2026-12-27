---
id: BL-848
title: Take cache for a file in snip view when the working directory has an entry of that name
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary/BatCommand.cs, Original/Bat/Snip.Bat.UnitTests/BatCommandTests.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-848 — Take cache for a file in snip view when the working directory has an entry of that name

## Goal

snip view cache prints the entry named cache in the working directory when there is one, as bat 0.27.0 does.

## Context

Found in BL-648 on Windows: with a folder named `cache` in the working directory, bat takes `cache` for a file argument, and snip view runs the subcommand. Measure a file, a folder and `cache --clear` with the pinned bat first, its config and cache directories pointed at a temporary directory.

## Acceptance criteria

- [ ] With a file, and with a folder, named cache in the working directory, snip view cache and snip view cache --clear match bat, pinned by unit tests and a differential test.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: 62b57930.
