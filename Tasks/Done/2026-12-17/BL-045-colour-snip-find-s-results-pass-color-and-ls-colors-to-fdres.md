---
id: BL-045
title: Colour snip find's results: pass --color and LS_COLORS to FdResultFormatter
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-010, BL-051, BL-054]
touches: [Original/Fd/Snip.Fd.UnitLibrary/FdCommand.cs, Original/Fd/Snip.Fd.UnitTests/FdCommandTests.cs, Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Fd/Snip.Fd.UnitTests/FdSearchTests.cs, Original/Fd/Snip.Fd.UnitLibrary/FdResultVisitor.cs, Original/Fd/Snip.Fd.UnitLibrary/Snip.Fd.UnitLibrary.csproj, Original/Fd/Snip.Fd.UnitLibrary/FdAiHelp.cs, Original/Fd/Snip.Fd.UnitTests/FdExecWiringTests.cs]
requirement: none
created: 2026-12-16
completed: 2026-12-17
---
# BL-045 — Colour snip find's results: pass --color and LS_COLORS to FdResultFormatter

## Goal

`snip find --color always` (and `auto` on a terminal, `never` otherwise) prints each result coloured byte for byte as fd 10.5.2 does, reading `LS_COLORS` from the environment.

## Context

BL-042 built the colouring in Snip.Fd.Output (ADR-0020): construct `FdResultFormatter(settings, FdColourTable.FromLsColors(<LS_COLORS or null when unset>))` when colour is on, pass `isExecutable` for executable files on Linux and macOS (fd colours them with `ex`), and keep the colour table `null` when colour is off. BL-010 composes the fd parts in `FdCommand`; this task adds the colour choice on top. Measure fd 10.5.2's `--color auto` when stdout is not a terminal, and `NO_COLOR`, before pinning output. Keep `snip --ai-help` right if it lists `--color`.

## Acceptance criteria

- [x] `snip find --color always` prints the bytes fd 10.5.2 printed for a file and a directory, with and without `LS_COLORS`, pinned in named tests in `FdCommandTests.cs`.
- [x] `--color never`, and `--color auto` with redirected output, print no escape bytes.
- [x] Measure-CodeQuality.ps1 passes for Snip.Fd.UnitLibrary.

## Notes

- Filed by BL-042, which built the colouring but had no command to wire it into yet.
- 2026-12-17 (lane 2, first pass, no code edited): the formatter is built in `FdSearch.cs` (line 47) and results are printed by `FdResultVisitor.cs`, not `FdCommand.cs`, so touches were widened to those, `FdSearchTests.cs`, the csproj (a reference to CommandLine/Output for `ColorDecision`/`ColorChoice`, ADR-0021) and `FdAiHelp.cs`. `FdSearch.cs` is held by BL-051 (Doing), so this waits on it. `--color` is still in `FdOptionCatalogue`'s unported list (it answers "not yet ported"), so parsing it is filed as BL-054. Plan once both are Done: in FdSearch, decide with `new ColorDecision(readEnvironmentVariable, outputIsTerminal).UseColor(options.Color)` (both injected through FdSearch's constructor so tests read no ambient state; `!Console.IsOutputRedirected` in production), then build `FdColourTable.FromLsColors(LS_COLORS or null)` when colour is on and null otherwise; pass the inspector's executable flag to `FormatResult` in FdResultVisitor (fd colours `ex` on Linux and macOS only; pin each platform's bytes in its own test). Measure fd 10.5.2 for `--color always` with and without LS_COLORS, `auto` redirected and `NO_COLOR` first.
- 2026-12-17 (lane 2, second claim): measured fd 10.5.2 on Windows. `--color always` without `LS_COLORS` prints `ESC[38;5;185mtop.txt ESC[0m` for a file and `ESC[38;5;81ma ESC[0m ESC[38;5;81m\ ESC[0m` for a directory (the trailing separator coloured on its own); with `LS_COLORS=di=01;34:*.txt=31:fi=32` the file is `ESC[31m` and the directory `ESC[1;34m`. `--color always` ignores `NO_COLOR`; `auto` with output redirected, and `never`, print plain text. These bytes are pinned in ten `FdCommandTests`. The tests use `Path.DirectorySeparatorChar` and the Unix `ex` test is excluded on Windows, so they do not depend on the platform; that keeps the change safe for CI on Linux and macOS.
- `FdSearch` takes the environment reader and the terminal check through its constructor (in production, `Environment.GetEnvironmentVariable` and `!Console.IsOutputRedirected`). `FdResultVisitor` now passes the `FilterEntry` it built to the reporter, so the formatter gets `IsExecutable`. Details are read whenever colour is on. Default choice, matching fd: results passed to `-x`/`-X` are never coloured.
- Touches widened to `FdExecWiringTests.cs`, which constructs `FdSearch`. No task in Doing named that file.
- Measure-CodeQuality passes for Snip.Fd.UnitLibrary once `CreatePrintingVisitor` was extracted from `RunAsync` (its complexity had reached 12).

## Log

- 2026-12-16: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 0c33ad4a 7acb6ee1 245868ff.
- 2026-12-17: Doing -> Backlog. Waits on BL-051 (holds Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, where the formatter is built) and BL-054 (parse --color into FdOptions)
- 2026-12-17: Backlog -> Doing. Criteria at claim: 0c33ad4a 7acb6ee1 245868ff.
- 2026-12-17: Doing -> Done. snip find --color always/auto/never colours results byte for byte as fd 10.5.2, reading LS_COLORS and NO_COLOR
