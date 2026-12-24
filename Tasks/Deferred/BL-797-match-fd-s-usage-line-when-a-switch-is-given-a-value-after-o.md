---
id: BL-797
title: Match fd's usage line when a switch is given a value after other arguments
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary/FdUsageErrors.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdCommandLineReader.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdUsedArguments.cs, Original/Fd/Snip.Fd.Options.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-797 — Match fd's usage line when a switch is given a value after other arguments

## Goal

`snip find` shows the arguments already read in the usage line of clap's "unexpected value" error, as fd does.

## Context

`FdUsageErrors.UnexpectedValue` always writes `<switch> [pattern] [path]...`. fd 10.5.2 for Windows (measured) writes, after `Usage: fd.exe `:

- `fd zzz --hidden=x`: `--hidden [pattern] [path]...`, as snip does
- `fd zzz s --hidden=x`: `--hidden <pattern> [path]...`
- `fd -I zzz s --hidden=x`: `--no-ignore --hidden <pattern> [path]...`

clap counts a positional only once the next argument it accepts is read, so the last one given still shows in square brackets.

## Acceptance criteria

- [ ] Unit tests pin the three measured cases to fd 10.5.2's standard error and exit code 2.
- [ ] Measure-CodeQuality.ps1 passes for Snip.Fd.Options.UnitLibrary.

## Notes

- Found while finishing BL-584.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
