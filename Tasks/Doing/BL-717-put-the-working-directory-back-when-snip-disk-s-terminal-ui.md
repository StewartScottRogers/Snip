---
id: BL-717
title: Put the working directory back when snip disk's terminal UI ends
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/TuiMachine.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/TuiSession.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-717 — Put the working directory back when snip disk's terminal UI ends

## Goal

A `snip disk` terminal session that follows the listed directory leaves the calling process in the working directory it started in.

## Context

Found in BL-691. `TuiSession.FollowListedDirectory` calls `Directory.SetCurrentDirectory`, as gdu's `chdir`, when the option for it is on. gdu's process ends with the session; an application that runs `snip disk` through `Snip.Api` on a terminal goes on in the last listed directory, and relative paths of its later runs change. The MCP server is not affected: it opens no terminal. The console is not either.

## Acceptance criteria

- [ ] A unit test ends a session that followed a directory, normally and by an exception, and finds the machine back in the directory it started in.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: 5873dbfb.
