---
id: BL-976
title: Never read or write another file for a relative path when the working folder of a .NET API or MCP server call is not UTF-8
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Hosts/Api, Hosts/Mcp/Snip.Mcp.UnitLibrary, Hosts/Mcp/Snip.Mcp.UnitTests]
requirement: none
created: 2026-12-26
completed:
---
# BL-976 — Never read or write another file for a relative path when the working folder of a .NET API or MCP server call is not UTF-8

## Goal

On Linux and macOS a call through the .NET API or the MCP server never reads or writes a file of another folder because the host's working folder is not UTF-8.

## Context

ADR-0468 checks the working folder only in the `snip` executable. .NET makes a relative path absolute from a working folder read with U+FFFD, so a program that uses the .NET API in such a folder can rewrite a file of the folder beside it (`data -I`), and the MCP server can show one. Not measured; the executable was (BL-964). `UnreadableWorkingDirectory` in `Shared/UnixPaths` can tell. `find`, `list`, `disk` and `duplicates` read the working folder by its bytes.

## Acceptance criteria

- [ ] A test on Linux pins that a .NET API call with a relative path, in a working folder that is not UTF-8, neither reads nor writes the folder beside it, and says why.
- [ ] The same is pinned for the MCP server.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-26: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: 53980962 2b9c3126 45a3a303.
