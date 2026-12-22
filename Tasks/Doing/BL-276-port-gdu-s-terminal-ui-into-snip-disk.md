---
id: BL-276
title: Port gdu's terminal UI into snip disk
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-088]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary, Original/Gdu/Snip.Gdu.Tui.UnitTests, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduUnportedOptions.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Snip.slnx]
requirement: none
created: 2026-12-18
completed:
---
# BL-276 — Port gdu's terminal UI into snip disk

## Goal

snip disk runs gdu 6.0.0's interactive terminal UI when standard output is a terminal (or with --interactive), instead of answering not yet ported.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md); its Go source at tag v6.0.0 may be read, and the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Today snip disk answers this through GduUnportedOptions (ADR-0132, BL-088): remove its line there when it is ported, and list the option in GduAiHelp. Scope: gdu's tview UI (internal/tui): browsing, sorting, deleting (--no-delete, trash), viewing files, spawning a shell, the mouse and the colour settings of the config file. The BCL has no terminal UI library: build what is needed by hand in its own Snip.Gdu.Tui.UnitLibrary (new-project skill), held to the same gates. Split it into smaller tasks first if it does not fit one run.

## Acceptance criteria

- [ ] Snip.Gdu.Tui.UnitLibrary exists with its .UnitTests project, in Snip.slnx.
- [ ] snip disk with standard output a terminal and no -n shows gdu's directory listing UI and quits on q, as the pinned gdu does.
- [ ] GduUnportedOptions no longer refuses the terminal UI, and snip --ai-help describes it.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Claimed for a subagent Criteria at claim: 22bb2c1d 71f4303b 190b163c 96de3cbe.
