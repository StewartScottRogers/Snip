---
id: BL-501
title: Decide what the MCP server may write or run through snip find, disk, csv in2csv and data
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Hosts/Mcp, CommandLine/Composition, Documentation/Planning/Decisions, Documentation/Product/Upstreams/Csvkit.md, DOWNLOAD.md, README.md, Shared/SideEffects, Directory.Build.props, Snip.slnx, .claude/skills/new-project/SKILL.md, Original/Fd/Snip.Fd.Exec.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary/Preprocessing/SystemChildProcessStarter.cs, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary/Snip.Ripgrep.Searcher.UnitLibrary.csproj, Original/Gdu/Snip.Gdu.UnitLibrary/GduOutputFile.cs, Original/Gdu/Snip.Gdu.UnitLibrary/Snip.Gdu.UnitLibrary.csproj, Original/Miller/Snip.Miller.UnitLibrary/MillerDiskFiles.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerProcesses.cs, Original/Miller/Snip.Miller.UnitLibrary/Snip.Miller.UnitLibrary.csproj, Original/Csvkit/Snip.Csvkit.In2csv.UnitLibrary, Original/Csvkit/Snip.Csvkit.Sqlite.UnitLibrary, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/History, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Snip.Fzf.Finder.UnitLibrary.csproj, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop]
requirement: none
created: 2026-12-22
completed:
---
# BL-501 — Decide what the MCP server may write or run through snip find, disk, csv in2csv and data

## Goal

An ADR says, for every Snip command, what an MCP call may write or run, and the server and its tools' descriptions follow it.

## Context

Found by BL-335. ADR-0183 stops csvsql and sql2csv changing database files through the MCP server; nothing covers the rest. A call can still run any program (`snip find -x`/`-X`, `snip data`'s `system`, `exec` and piped redirects) and write files (`snip disk -o`, `snip csv in2csv --write-sheets`, `snip data`'s `tee`, `split` and redirects). The server's README says it does not confine which files a command can reach. ADR-0183 refuses at the file seam, not by reading arguments, because options can be shortened and SQL can write in many ways; the same reasoning applies here.

## Acceptance criteria

- [ ] An ADR lists each command that can write or run something and says whether an MCP call may, and why.
- [ ] Whatever it refuses is refused below argument parsing, and a unit test per case shows that no file is written and no process started.
- [ ] Each affected tool's description in `tools/list` says what it may write or run, or that it may not; the MCP README agrees.
- [ ] The quality gates hold for every library changed.

## Notes

- From BL-383: `snip fuzzy -1 --bind start:reload:CMD` (also `-0`) runs `CMD` through the shell without a terminal, so an MCP call can run any program that way too.
- From BL-278: `snip disk --db FILE` creates or replaces a gdu SQLite database (`Snip.Gdu.Storage`, `ScanDatabase`; it refuses any other file), so an MCP call can too (ADR-0205).
If the ADR refuses something in a port, file one task per port or widen `touches`.

- `touches` widened to the shared library that holds the gate and to each port file that starts a program or writes a file. None overlaps a task in Doing; `Snip.Fzf.Process` (BL-496) does, so its own two places are a follow-up task.


## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: f4ccf75c aff6563b 6c776991 6ad09145.
- 2026-12-22: Doing -> Backlog. Returned from Doing at shift start: no lane held it and no work for it exists anywhere (no uncommitted work, no parked branch, no lane branch ahead of the shift branch).
- 2026-12-22: Backlog -> Doing. Criteria at claim: f4ccf75c aff6563b 6c776991 6ad09145.
