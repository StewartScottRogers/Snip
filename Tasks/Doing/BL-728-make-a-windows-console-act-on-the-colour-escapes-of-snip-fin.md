---
id: BL-728
title: Make a Windows console act on the colour escapes of snip find, search, list, view, json and data
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-308]
touches: [Hosts/Snip/Snip.Console, Hosts/Snip/Snip.Console.UnitTests, Shared/StandardStreams, Original/Gdu/Snip.Gdu.UnitLibrary/WindowsConsoleEscapes.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-728 — Make a Windows console act on the colour escapes of snip find, search, list, view, json and data

## Goal

In a Windows console window that starts without virtual terminal processing, every `snip` command that writes colour escapes shows colours, not the escapes' text.

## Context

Found by BL-308 (ADR-0294). A console window (`conhost`) on Windows starts with output mode 3: escapes are shown as text. Windows Terminal's pseudo-console starts with mode 7. `snip disk` turns the mode on itself (`WindowsConsoleEscapes` in `Snip.Gdu`), and `Shared/TerminalDevices` does for full-screen programs. A search of the code found no other place that does, so the other commands' colours are probably shown as `←[31m` there; this was not measured. Measure each command and its pinned upstream in such a window first, then prefer one place all ports use over one copy a port.

## Acceptance criteria

- [ ] The task's Notes record, for each command that colours its output, what it and its upstream show in a console window that starts with mode 3.
- [ ] Each command found to show escapes as text shows colours there, and the call that turns the mode on exists once in the code.
- [ ] Redirected output is unchanged: the fast tests and the differential tests are green.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: 1d46031c ca4875af dd735875.
