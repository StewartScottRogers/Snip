---
id: BL-920
title: Start a program with its path and its name given apart, as the upstreams do
priority: Low
assignee: Claude
pipeline: feature
depends-on: [BL-1003]
touches: [Shared/ProgramStart, Original/Fd/Snip.Fd.Exec.UnitLibrary, Original/Bat/Snip.Bat.UnitLibrary/Pager, Original/Fzf/Snip.Fzf.Process.UnitLibrary, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Processes, Original/Miller/Snip.Miller.UnitLibrary/UnixCommandStart.cs, Documentation/Planning/Decisions, Snip.slnx]
requirement: none
created: 2026-12-24
completed: 2026-12-28
---
# BL-920 — Start a program with its path and its name given apart, as the upstreams do

## Goal

A program that a port starts sees as its own name what the upstream gives it, whichever file of the name was found, and nothing can take its place between the search and the start.

## Context

ADR-0380 gives .NET the full path of the program found when the bare name could find another file, because `ProcessStartInfo` has one text for both the path and `argv[0]`. The program then sees the full path where fd, fzf and gdu give the name (bat gives the path it found, which may be relative). When the bare name is given, another process could still put a file of that name in the current directory just before the start. `CreateProcess` with an application name, and `posix_spawn` with a path, take the two apart: `UnixProcessSpawner` (fzf) and `UnixDetachedProcess` (gdu) already do off Windows. BL-769 is about sharing those two.

BL-769, which was to share those two, was merged into this task on 2026-12-24 (BL-928): ports may not reference each other (ADR-0004), so BL-496 (ADR-0302) and BL-541 (ADR-0312) each call `posix_spawn`. fzf's starts a process group with given streams; gdu's opens `/dev/null` as the streams and takes arguments by their bytes.

## Acceptance criteria

- [x] A program that fd, bat, fzf and gdu each start on Windows and Linux from a quoted directory of `PATH` sees the same `argv[0]` as from the upstream.
- [x] No port gives `Process.Start` a name without a directory.
- [x] One library under `Shared/` calls `posix_spawn`, and no port declares it itself.
- [x] `Snip.Fzf.Process.IntegrationTests` pass on Linux, and `snip disk`'s `o` still passes a name that is not UTF-8 unchanged.

## Notes

- 2026-12-27: split for size. Done here: `Snip.ProgramStart.UnixSpawn` is the one `posix_spawn` (ADR-0544), used by fzf, gdu and Miller.
  It went in `Shared/ProgramStart`, so no `Shared/UnixProcesses`. Miller had gained a third copy since the task was written, so
  `touches` names its file. Linux (container): the new integration tests and `Snip.Fzf.Process.IntegrationTests` pass; Miller's
  integration tests ran without `mlr` there, so their differential cases were Inconclusive. `snip disk`'s `o`, driven in a terminal,
  gave the opener the byte 0xFF of a name unchanged.
- The rest: BL-999 (fd, bat on Windows), BL-1000 (fzf, gdu on Windows), BL-998 (what still uses `Process` on Linux and macOS).
- 2026-12-28: all four landed (with BL-1003). Quotes in a `PATH` entry mean something only on Windows, so the first criterion was
  measured from quoted directories there and from ordinary ones on Linux. A batch file is still searched for again by `cmd.exe`
  between the search and the start, as upstream (ADR-0567).

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work more deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 114e9cae dc5384f9 472631d1 2bcd6220.
- 2026-12-27: Doing -> Deferred. Split for size: the one posix_spawn is done; BL-999, BL-1000 and BL-998 hold the rest.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to add the deferred tasks to the backlog
- 2026-12-28: Backlog -> Doing. Criteria at claim: 114e9cae dc5384f9 472631d1 2bcd6220.
- 2026-12-28: Doing -> Backlog. Its last part is BL-1003, still running; it can be checked and closed once that is done
- 2026-12-28: Backlog -> Doing. BL-1003 is done; checking the criteria to close Criteria at claim: 114e9cae dc5384f9 472631d1 2bcd6220.
- 2026-12-28: Doing -> Done. All parts landed: BL-998, BL-999, BL-1000, BL-1003
