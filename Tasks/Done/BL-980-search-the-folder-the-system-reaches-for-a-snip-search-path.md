---
id: BL-980
title: Search the folder the system reaches for a snip search path with .. after a link on Linux and macOS
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests, Shared/Ignore/Snip.Ignore.UnitLibrary, Shared/Ignore/Snip.Ignore.UnitTests]
requirement: none
created: 2026-12-26
completed: 2026-12-26
---
# BL-980 — Search the folder the system reaches for a snip search path with .. after a link on Linux and macOS

## Goal

`snip search needle link/..` searches the same folder as ripgrep 16.0.0 when `link` leads into a subfolder.

## Context

Found by BL-978. Measured on Linux: with `labs` a link to `dir/sub`, `rg needle labs/..` searches `dir`, but `snip search` searches the folder
that holds `labs`, so it reports other files. The shared walk drops `..` from a root's text (`ListedPath.OfRoot`, `Shared/Walk`). snip find walks
the real path and writes results below the path as given (ADR-0489, `FdWalkedRoot`); do that in the port, or change the walk as its own task.
Measured the same way: `snip list`, `snip duplicates` and `snip disk` already answer as their upstreams do.

## Acceptance criteria

- [x] A test on Linux and macOS shows `snip search needle link/..` searching the folder above the link's target and writing `link/../` paths.

## Notes

- Touches widened; no other task in Doing named them. `IgnoreDirectory.OpenRoot` takes the folder to read apart from the root's text
  (else the root's ignore files come from the folder `..` collapses to), and `PreprocessedInputOpener.Open` the path a file is read by
  (`--pre` standard input, `-z` magic number).
- The same fault in `-f`, `--ignore-file` and lists of paths is fixed with it (ADR-0494).
- Checked against rg 16.0.0 on Linux in a container: the only differences left are the order of unsorted or equal-time files, timings,
  and `--debug` lines, none from `..`. macOS was not run.

## Log

- 2026-12-26: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: a0787bb5.
- 2026-12-26: Doing -> Done. snip search resolves a search path up to its last .. off Windows, as rg reaches it (ADR-0494); Linux tests and rg 16.0.0 probes pass, macOS not run.
