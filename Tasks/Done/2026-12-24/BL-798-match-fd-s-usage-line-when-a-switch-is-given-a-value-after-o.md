---
id: BL-798
title: Match fd's usage line when a switch is given a value after other arguments
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary/FdUsageErrors.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdCommandLineReader.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdUsedArguments.cs, Original/Fd/Snip.Fd.Options.UnitTests]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-798 — Match fd's usage line when a switch is given a value after other arguments

## Goal

`snip find` shows the arguments already read in the usage line of clap's "unexpected value" error, as fd does.

## Context

`FdUsageErrors.UnexpectedValue` always writes `<switch> [pattern] [path]...`. fd 10.5.2 for Windows (measured) writes, after `Usage: fd.exe `:

- `fd zzz --hidden=x`: `--hidden [pattern] [path]...`, as snip does
- `fd zzz s --hidden=x`: `--hidden <pattern> [path]...`
- `fd -I zzz s --hidden=x`: `--no-ignore --hidden <pattern> [path]...`

clap counts a positional only once the next argument it accepts is read, so the last one given still shows in square brackets.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

- Found while finishing BL-584.

Closed by BL-928 without building it, by the rule of ADR-0395: only a usage line differs. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Unit tests pin the three measured cases to fd 10.5.2's standard error and exit code 2.
- Measure-CodeQuality.ps1 passes for Snip.Fd.Options.UnitLibrary.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only a usage line differs.
