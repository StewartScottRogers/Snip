---
id: BL-471
title: Open fzf's --history file while the options are read, under -f too, in snip fuzzy
priority: Low
assignee: Claude
pipeline: feature
depends-on: [BL-379, BL-383]
touches: [Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionsParser.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfArgumentReader.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionTable.cs, Original/Fzf/Snip.Fzf.Options.UnitTests/FzfOptionsParserTests.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/History, Original/Fzf/Snip.Fzf.Finder.UnitTests/History, Original/Fzf/Snip.Fzf.UnitLibrary/FzfCommand.cs, Original/Fzf/Snip.Fzf.UnitTests/FzfCommandTests.cs]
requirement: none
created: 2026-12-21
completed: 2026-12-24
---
# BL-471 — Open fzf's --history file while the options are read, under -f too, in snip fuzzy

## Goal

`snip fuzzy` opens each `--history` file at the moment fzf 0.76.0 does, while it reads the options, so its errors come in fzf's order, with fzf's prefix, and under `-f` as well.

## Context

BL-379 opens the file when the finder starts (`FzfHistory.Open`, called by `FzfHistoryPart`) and throws `FzfHistoryException` with fzf's message. fzf does it in `parseOptions` (`src/options.go` at v0.76.0, MIT, ADR-0003). Measured with the pinned fzf on Windows and in WSL, 2026-12-21:

- `fzf -f a --history=nope/x` fails: `invalid history file: open nope/x: no such file or directory`, exit code 2. `-f a --history=h` with no `h` creates it empty and filters as usual.
- From `FZF_DEFAULT_OPTS` the message has the prefix `$FZF_DEFAULT_OPTS: `; from the file `opts` that `FZF_DEFAULT_OPTS_FILE` names, `opts: `.
- The first bad option wins: `--history=nope/x --color=zz` reports the history, `--color=zz --history=nope/x` the colour.
- `--history-size` in `FZF_DEFAULT_OPTS` does not apply to a `--history` on the command line: the size starts again at 1000 for each source, unless a history is already open. `FzfOptions.InteractiveOrder` does not say which source an option came from, so `FzfHistory.Open` uses the size today.

`FzfOptionsParser` reads files only through the functions it is given (`readDefaultOptionsFile`, `directoryExists`); opening a history needs another such seam. The finder must not open the file a second time in a way that changes the outcome.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Found by BL-379.

Closed by BL-928 without building it, by the rule of ADR-0395: only the order and prefix of errors, and a history file under -f, differ. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Tests in `Snip.Fzf.Options.UnitTests` pin the two prefixes, the order of errors in both directions, and the size for `--history-size` in `FZF_DEFAULT_OPTS` with `--history` on the command line.
- Tests in `Snip.Fzf.UnitTests/FzfCommandTests.cs` pin that `-f a --history=PATH` creates a missing file, and that a path in a missing folder prints fzf's message and exits 2, in a temporary directory or with a fake file system.
- `dotnet build` is clean, the fast tests are green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Options.UnitLibrary,Snip.Fzf.Finder.UnitLibrary,Snip.Fzf.UnitLibrary` passes every gate.

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the order and prefix of errors, and a history file under -f, differ.
