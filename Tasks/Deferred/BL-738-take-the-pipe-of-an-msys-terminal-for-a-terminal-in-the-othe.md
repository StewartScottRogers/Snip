---
id: BL-738
title: Take the pipe of an MSYS terminal for a terminal in the other commands
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-734]
touches: [Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/RipgrepEnvironment.cs, Original/Eza/Snip.Eza.UnitLibrary/EzaConsole.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduEnvironment.cs, Original/Bat/Snip.Bat.UnitLibrary/Pager/SystemPagerProcesses.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-738 — Take the pipe of an MSYS terminal for a terminal in the other commands

## Goal

`snip find`, `search`, `list`, `disk` and `view` treat a Git Bash window without ConPTY (`MSYS=disable_pcon`, or an old Git) as their pinned upstreams do.

## Context

Left over from BL-734 (ADR-0298), which did this for `snip data`. There standard output is a named pipe, `Console.IsOutputRedirected` is true, and these commands take it for a pipe: no colours, headings, grid or pager. `MsysTerminal.IsWrittenToBy` in `Snip.StandardStreams` tells the pipe from others. Not measured yet: whether each upstream takes that pipe for a terminal, and what width it uses, since the pipe has none to ask for.

To measure: `MSYS=disable_pcon mintty -w hide -l <log> -e /usr/bin/bash <script>` keeps the bytes the window got.

## Acceptance criteria

- [ ] Each upstream is measured in mintty with `MSYS=disable_pcon`, and the result is under Notes.
- [ ] Each command whose upstream takes the pipe for a terminal does so too, pinned by a unit test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
