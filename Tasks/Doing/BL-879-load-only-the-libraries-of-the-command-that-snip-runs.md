---
id: BL-879
title: Load only the libraries of the command that snip runs
priority: Low
assignee: Claude
pipeline: direct
depends-on: []
touches: [CommandLine/Composition/Snip.Composition.UnitLibrary/CommandCatalogue.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-879 — Load only the libraries of the command that snip runs

## Goal

`snip data` loads no library of another command, so that a managed snip starts sooner.

## Context

Found in BL-868. `CommandCatalogue.All` makes every command, so each run loads the libraries of all ten. Measured on Windows: when the content of snip's libraries is new to the computer, loading them takes 40 to 50 s, several of them more than a second each; a later run takes 1 to 2 s from start to end. The native snip of the releases is one file and was not measured. The .NET tool package for Windows is managed.

## Acceptance criteria

- [ ] The time and the number of libraries loaded by one `snip data` run are measured before and after, in a first and a later run.
- [ ] `snip --help`, the .NET API and the MCP server list the same commands in the same order as before.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: 0b78dccb e00aa4bd.
