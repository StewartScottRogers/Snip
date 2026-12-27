---
id: BL-879
title: Load only the libraries of the command that snip runs
priority: Low
assignee: Claude
pipeline: direct
depends-on: []
touches: [CommandLine/Composition/Snip.Composition.UnitLibrary, CommandLine/Composition/Snip.Composition.UnitTests, Documentation/Planning/Decisions/ADR-0522-the-command-catalogue-makes-a-command-when-more-than-its-name-is-asked-of-it.md, Documentation/Planning/Decisions/README.md, .claude/skills/new-project/SKILL.md]
requirement: none
created: 2026-12-24
completed: 2026-12-27
---
# BL-879 — Load only the libraries of the command that snip runs

## Goal

`snip data` loads no library of another command, so that a managed snip starts sooner.

## Context

Found in BL-868. `CommandCatalogue.All` makes every command, so each run loads the libraries of all ten. Measured on Windows: when the content of snip's libraries is new to the computer, loading them takes 40 to 50 s, several of them more than a second each; a later run takes 1 to 2 s from start to end. The native snip of the releases is one file and was not measured. The .NET tool package for Windows is managed.

## Acceptance criteria

- [x] The time and the number of libraries loaded by one `snip data` run are measured before and after, in a first and a later run.
- [x] `snip --help`, the .NET API and the MCP server list the same commands in the same order as before.

## Notes

- `DeferredSnipCommand` (ADR-0522) gives each catalogue entry its name and makes the port's command only when more is asked. No interface changed.
  `touches` was widened to the Composition library and tests, the ADR, its index and the new-project skill, which shows the registration line.
- Measured on Windows with `snip data --icsv --ocsv cat` on a three-line file, managed Release builds, two builds each way, seven other lanes
  loading the computer:
  - Assemblies loaded: 75 before, 45 after; of them snip's own: 61 before, 31 after. No other port's library is loaded.
  - First run of a new build: 52.9 s and 56.5 s before, 24.1 s and 22.9 s after.
  - Later runs, median of 15: 758 ms and 677 ms before, 564 ms and 640 ms after (fastest 414 and 368 ms before, 316 and 322 ms after).
- `snip --help` and `snip --ai-help all` are byte for byte the same before and after. The Native AOT publish for win-x64 builds and runs, and
  prints the same help. The API and MCP lists are the same catalogue, whose names and order the fast tests compare.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: 0b78dccb e00aa4bd.
- 2026-12-27: Doing -> Done. A run loads one command's libraries: snip data 61 to 31 of snip's assemblies (ADR-0522).
