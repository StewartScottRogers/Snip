---
id: BL-976
title: Never read or write another file for a relative path when the working folder of a .NET API or MCP server call is not UTF-8
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Hosts/Api, Hosts/Mcp/Snip.Mcp.UnitLibrary, Hosts/Mcp/Snip.Mcp.UnitTests, Hosts/Snip/Snip.Console, Shared/UnixPaths, Documentation/Planning/Decisions/ADR-0491-the-net-api-and-the-mcp-server-refuse-what-the-snip-executable-refuses-for-not-being-utf-8.md]
requirement: none
created: 2026-12-26
completed: 2026-12-26
---
# BL-976 — Never read or write another file for a relative path when the working folder of a .NET API or MCP server call is not UTF-8

## Goal

On Linux and macOS a call through the .NET API or the MCP server never reads or writes a file of another folder because the host's working folder is not UTF-8.

## Context

ADR-0468 checks the working folder only in the `snip` executable. .NET makes a relative path absolute from a working folder read with U+FFFD, so a program that uses the .NET API in such a folder can rewrite a file of the folder beside it (`data -I`), and the MCP server can show one. Not measured; the executable was (BL-964). `UnreadableWorkingDirectory` in `Shared/UnixPaths` can tell. `find`, `list`, `disk` and `duplicates` read the working folder by its bytes.

## Acceptance criteria

- [x] A test on Linux pins that a .NET API call with a relative path, in a working folder that is not UTF-8, neither reads nor writes the folder beside it, and says why.
- [x] The same is pinned for the MCP server.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- Measured on Linux without the check: through the command the hosts run, `view f` showed the file of the folder beside and `data -I` rewrote it.
- `touches` widened to `Shared/UnixPaths` and `Hosts/Snip/Snip.Console`: the refusal the executable had is now one class all three hosts ask (ADR-0491).
- Also refused through the .NET API: an argument with a lone surrogate, which .NET would open as U+FFFD.
- `disk`, `duplicates`, `find`, `list` and `search` run in such a folder and read their own files with relative paths, also their pattern, ignore and rule files (probed on Linux through the API, and through a real `snip-mcp`). `disk` refuses its file options itself.
- macOS was not tried: APFS refuses such names.

## Log

- 2026-12-26: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 53980962 2b9c3126 45a3a303.
- 2026-12-26: Doing -> Done. The .NET API and the MCP server refuse a working folder that is not UTF-8 as the executable does (ADR-0491)
