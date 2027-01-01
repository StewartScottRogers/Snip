---
id: BL-1020
title: Match the files of the working folder when snip fuzzy -f is run through the API or MCP server with no standard input
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Fzf/Snip.Fzf.UnitLibrary, Original/Fzf/Snip.Fzf.UnitTests, Hosts/Api, Hosts/Mcp, Original/Csvkit/Snip.Csvkit.UnitLibrary, Original/Csvkit/Snip.Csvkit.UnitTests, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-29
completed: 2026-12-29
---
# BL-1020 — Match the files of the working folder when snip fuzzy -f is run through the API or MCP server with no standard input

## Goal

`RunAsync(["fuzzy", "-f", "x"])` and the same `snip_fuzzy` call without `standardInput` match the files of the working folder, as `snip fuzzy -f x` at a terminal does.

## Context

Found beside BL-1019. Both hosts give `NoStandardInputReader` for no standard input (ADR-0583), which `fuzzy` does not yet look for (`FzfFilterCandidates`, `FzfFirstCandidates`, `FzfFinderSystem.InputIsTerminal`), so it matches nothing. A given text, `""` included, must go on being matched. Check that walking through the MCP server starts no program (`SideEffectGate`).

## Acceptance criteria

- [x] A unit test shows `fuzzy -f` matching the working folder with no standard input, and matching the text when one is given, `""` included.
- [x] The API documentation and README and the MCP tool description say what `fuzzy -f` does without a standard input.

## Notes

Checked every command for the same fault (ADR-0584). Only `csv` had it besides `fuzzy`: its tools ask whether standard input is a terminal. Fixed here, so `touches` widened to the two Csvkit projects and the ADR folder. `search` and `list` already tell the two apart; `duplicates`, `json`, `data`, `view`, `find` and `disk` answer an empty reader as a terminal with nothing typed, or do not ask. Nothing else to file.

## Log

- 2026-12-29: Created.
- 2026-12-29: Backlog -> Doing. Criteria at claim: b29eaf9e 10758db3.
- 2026-12-29: Doing -> Done. fuzzy -f through the API and MCP server with no standard input matches the working folder's files, and csv tools say there is no input
