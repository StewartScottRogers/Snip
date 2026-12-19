---
id: BL-164
title: Read and write UTF-8 on the snip console host
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Hosts/Snip/Snip.Console/Program.cs, Hosts/Snip/Snip.Console.UnitTests, Original/Fzf/Snip.Fzf.UnitLibrary/FzfHelpText.cs, Original/Fzf/Snip.Fzf.UnitTests/FzfCommandTests.cs, Documentation/Planning/Decisions/ADR-0141-the-snip-console-reads-and-writes-redirected-streams-as-utf-8.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-164 — Read and write UTF-8 on the snip console host

## Goal

snip reads standard input and writes standard output and error as UTF-8 on every platform, so `snip fuzzy --help` on Windows prints fzf's `┈`, `▌` and `··` rather than `?`.

## Context

Found in BL-079: Program.cs passes System.Console.In/Out/Error, which on Windows use the console code page, so `snip fuzzy --help > file` writes `?` for non-ASCII characters (fzf writes UTF-8) and `printf 'é\n' | snip fuzzy -f e` matches nothing (fzf prints `é`). Every port that prints non-ASCII text is affected. Decide (ADR) whether to wrap Console.OpenStandardInput/Output in UTF-8 readers and writers without a BOM.

## Acceptance criteria

- [x] `snip fuzzy --help` piped to a file is byte-identical to the pinned `fzf --help` on Windows.
- [x] `printf 'é\n' | snip fuzzy -f e` prints `é`, as fzf does.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Console passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Delivered: Program.cs wraps redirected streams in UTF-8; fzf help ends with its empty line; ADR-0141. Snip.Console and Snip.Fzf.UnitLibrary at 100% line and branch, 0 failing members.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 1707f0af 1246063e e73ab353.
- 2026-12-18: Doing -> Done. Redirected stdin/stdout/stderr are UTF-8: snip fuzzy --help > file matches fzf byte for byte under code page 437
