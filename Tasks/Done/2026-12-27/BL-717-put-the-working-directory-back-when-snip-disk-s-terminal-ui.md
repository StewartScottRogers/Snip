---
id: BL-717
title: Put the working directory back when snip disk's terminal UI ends
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/TuiMachine.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/TuiSession.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Launching/SpawnShellAction.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Original/Gdu/Snip.Gdu.UnitTests/ScriptedTerminal.cs]
requirement: none
created: 2026-12-23
completed: 2026-12-27
---
# BL-717 — Put the working directory back when snip disk's terminal UI ends

## Goal

A `snip disk` terminal session that follows the listed directory leaves the calling process in the working directory it started in.

## Context

Found in BL-691. `TuiSession.FollowListedDirectory` calls `Directory.SetCurrentDirectory`, as gdu's `chdir`, when the option for it is on. gdu's process ends with the session; an application that runs `snip disk` through `Snip.Api` on a terminal goes on in the last listed directory, and relative paths of its later runs change. The MCP server is not affected: it opens no terminal. The console is not either.

## Acceptance criteria

- [x] A unit test ends a session that followed a directory, normally and by an exception, and finds the machine back in the directory it started in.

## Notes

- The shell of `b` moves the process too, so `SpawnShellAction` moves through the session and is put back the same way.
- `touches` widened: that action, the project's `CLAUDE.md` (the new rule), `GduAiHelp.cs` (what `change-cwd` does) and
  `ScriptedTerminal.cs` (the new `TuiMachine.ReadWorkingDirectory` seam). No other task in Doing names them.
- A start directory that cannot be read (deleted) or gone back to by the end leaves the process where the UI left it.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: 5873dbfb.
- 2026-12-27: Doing -> Done. snip disk's terminal UI moves the process back to its start directory when it ends
