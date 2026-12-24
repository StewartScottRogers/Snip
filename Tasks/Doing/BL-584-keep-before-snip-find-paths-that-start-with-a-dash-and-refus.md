---
id: BL-584
title: Keep ./ before snip find paths that start with a dash and refuse an empty search path as fd does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-427]
touches: [Original/Fd/Snip.Fd.Output.UnitLibrary/FdPathText.cs, Original/Fd/Snip.Fd.Output.UnitTests, Original/Fd/Snip.Fd.Options.UnitLibrary/FdCommandLineReader.cs, Original/Fd/Snip.Fd.Options.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdSearchRoots.cs, Original/Fd/Snip.Fd.UnitTests]
requirement: none
created: 2026-12-22
completed:
---
# BL-584 — Keep ./ before snip find paths that start with a dash and refuse an empty search path as fd does

## Goal

`snip find` keeps `./` before a result that would otherwise start with `-`, walks a search path of `-` as fd does, and refuses an empty search path with clap's error.

## Context

ADR-0024. Measured on fd 10.5.2 for Windows, in a directory holding `-f` and `-d\g`:

- `fd` prints `./-f`, `./-d\` and `./-d\g`, where every other result loses its `./` (fd's `stripped_path`);
- `fd . -`, with a directory named `-`, prints `.\-\q`;
- `fd zzz ""` prints `error: a value is required for '[path]...' but none was supplied`, a blank line and the help footer, and exits 2. `snip find` searches the working directory instead.

## Acceptance criteria

- [ ] Unit tests pin the three measured cases to fd 10.5.2's stdout, stderr and exit code.
- [ ] Measure-CodeQuality.ps1 passes for Snip.Fd.Output.UnitLibrary, Snip.Fd.Options.UnitLibrary and Snip.Fd.UnitLibrary.

## Notes

- Found while finishing BL-427.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: f5d5b784 98922e22.
