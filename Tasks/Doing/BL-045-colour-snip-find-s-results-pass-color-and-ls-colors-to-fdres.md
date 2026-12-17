---
id: BL-045
title: Colour snip find's results: pass --color and LS_COLORS to FdResultFormatter
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-010, BL-051, BL-054]
touches: [Original/Fd/Snip.Fd.UnitLibrary/FdCommand.cs, Original/Fd/Snip.Fd.UnitTests/FdCommandTests.cs, Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Fd/Snip.Fd.UnitTests/FdSearchTests.cs, Original/Fd/Snip.Fd.UnitLibrary/FdResultVisitor.cs, Original/Fd/Snip.Fd.UnitLibrary/Snip.Fd.UnitLibrary.csproj, Original/Fd/Snip.Fd.UnitLibrary/FdAiHelp.cs]
requirement: none
created: 2026-12-16
completed:
---
# BL-045 — Colour snip find's results: pass --color and LS_COLORS to FdResultFormatter

## Goal

`snip find --color always` (and `auto` on a terminal, `never` otherwise) prints each result coloured byte for byte as fd 10.5.2 does, reading `LS_COLORS` from the environment.

## Context

BL-042 built the colouring in Snip.Fd.Output (ADR-0020): construct `FdResultFormatter(settings, FdColourTable.FromLsColors(<LS_COLORS or null when unset>))` when colour is on, pass `isExecutable` for executable files on Linux and macOS (fd colours them with `ex`), and keep the colour table `null` when colour is off. BL-010 composes the fd parts in `FdCommand`; this task adds the colour choice on top. Measure fd 10.5.2's `--color auto` when stdout is not a terminal, and `NO_COLOR`, before pinning output. Keep `snip --ai-help` right if it lists `--color`.

## Acceptance criteria

- [ ] `snip find --color always` prints the bytes fd 10.5.2 printed for a file and a directory, with and without `LS_COLORS`, pinned in named tests in `FdCommandTests.cs`.
- [ ] `--color never`, and `--color auto` with redirected output, print no escape bytes.
- [ ] Measure-CodeQuality.ps1 passes for Snip.Fd.UnitLibrary.

## Notes

- Filed by BL-042, which built the colouring but had no command to wire it into yet.
- 2026-12-17 (lane 2, first pass, no code edited): the formatter is built in `FdSearch.cs` (line 47) and results are printed by `FdResultVisitor.cs`, not `FdCommand.cs`, so touches were widened to those, `FdSearchTests.cs`, the csproj (a reference to CommandLine/Output for `ColorDecision`/`ColorChoice`, ADR-0021) and `FdAiHelp.cs`. `FdSearch.cs` is held by BL-051 (Doing), so this waits on it. `--color` is still in `FdOptionCatalogue`'s unported list (it answers "not yet ported"), so parsing it is filed as BL-054. Plan once both are Done: in FdSearch, decide with `new ColorDecision(readEnvironmentVariable, outputIsTerminal).UseColor(options.Color)` (both injected through FdSearch's constructor so tests read no ambient state; `!Console.IsOutputRedirected` in production), then build `FdColourTable.FromLsColors(LS_COLORS or null)` when colour is on and null otherwise; pass the inspector's executable flag to `FormatResult` in FdResultVisitor (fd colours `ex` on Linux and macOS only; pin each platform's bytes in its own test). Measure fd 10.5.2 for `--color always` with and without LS_COLORS, `auto` redirected and `NO_COLOR` first.

## Log

- 2026-12-16: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 0c33ad4a 7acb6ee1 245868ff.
- 2026-12-17: Doing -> Backlog. Waits on BL-051 (holds Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, where the formatter is built) and BL-054 (parse --color into FdOptions)
- 2026-12-17: Backlog -> Doing. Criteria at claim: 0c33ad4a 7acb6ee1 245868ff.
