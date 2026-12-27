---
id: BL-969
title: Never search another file for one whose name is not UTF-8 in snip search
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests, Original/Ripgrep/Snip.Ripgrep.Printer.UnitLibrary, Shared/ProgramStart, Original/Fd/Snip.Fd.Exec.UnitLibrary, Original/Fd/Snip.Fd.Exec.UnitTests, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Product/Upstreams/Ripgrep.md, Documentation/Planning/Decisions/ADR-0473-snip-search-reads-writes-and-passes-on-the-bytes-of-a-name-that-is-not-utf-8.md, Documentation/Planning/Decisions/README.md, Hosts/Snip/Snip.Console, Hosts/Snip/Snip.Console.UnitTests, Conformance/Harness/Snip.Conformance.IntegrationTests/NotUtf8ArgumentRefusalTests.cs]
requirement: none
created: 2026-12-25
completed: 2026-12-26
---
# BL-969 — Never search another file for one whose name is not UTF-8 in snip search

## Goal

On Linux and macOS `snip search` never searches, runs `--pre` on or names another file than the one it found.

## Context

Measured on Linux in BL-964, against rg 16.0.0, with `bad` + `FF` holding `1111` beside `bad` + U+FFFD holding `22222222`:

- `snip search -l 1111 d` finds nothing, and `snip search . d` prints the lines of the second file twice; rg finds each file's own. The same goes for a folder of such a name.
- `snip search --files-without-match 1111 d` names the second file twice, so a script that deletes what it prints acts for the wrong reason.
- `snip search . d/bad<FF>`, and any search inside a working folder of such a name, reads the file or folder beside it. `--pre cat` is run on it too.

ADR-0447 has the rule `snip duplicates` keeps: a name that could be another file's is left out with a warning. `Shared/UnixPaths` reads names, arguments and the working directory by
their bytes (ADR-0297, ADR-0423). `Snip.Walk` lists folders for `snip find`, `snip search` and `snip fuzzy`: if it must change, file that as its own task first, as the board asks.

Since BL-967 (ADR-0468) the `snip` executable refuses `search` with an argument or working folder that is not UTF-8. To search such a root, add `search` to `CommandsReadingByBytes` in `Hosts/Snip/Snip.Console/UnreadableNames.cs` once every file is opened by bytes, and change the `search` rows of its tests and of `NotUtf8ArgumentRefusalTests`.

## Acceptance criteria

- [x] Differential tests on Linux pin the cases above against rg: every line and name printed is of the file that holds it, or the file is left out and a message says why.
- [x] A test on Linux pins a root and a working folder that are not UTF-8: nothing beside them is read, and `--pre` is not run on it.
- [x] A line in `KnownDifferences.txt` says what is still not as rg does, if anything.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- 2026-12-26: Done as ADR-0473. On Linux the 43 cases of `RipgrepNameBytesDifferentialTests` match rg 16.0.0; `search` is now one of `CommandsReadingByBytes`. macOS was not measured. No follow-up task filed.

- 2026-12-26: `touches` widened (no task in Doing names these files): the printer writes the names, the searcher starts `--pre`, and `ByteKeepingCommandLine` moved from fd to `Shared/ProgramStart` for both. `Shared/Walk` did not change (ADR-0473).

## Log

- 2026-12-25: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 0de599b2 7e5540da e963868f 45a3a303.
- 2026-12-26: Doing -> Done. snip search reads, writes and passes on the bytes of a name that is not UTF-8 (ADR-0473).
