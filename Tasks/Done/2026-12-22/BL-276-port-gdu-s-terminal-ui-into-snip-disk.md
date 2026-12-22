---
id: BL-276
title: Port gdu's terminal UI into snip disk
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-088]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary, Original/Gdu/Snip.Gdu.Tui.UnitTests, Original/Gdu/Snip.Gdu.UnitLibrary, Original/Gdu/Snip.Gdu.UnitTests, Shared/TerminalDevices, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary, Original/Fzf/Snip.Fzf.Terminal.UnitTests, Directory.Build.props, .gitattributes, Tasks/SharedListFiles.txt, Documentation/Product/Upstreams/Gdu.md, Documentation/Planning/Decisions/ADR-0196-gdu-s-terminal-ui-is-drawn-by-hand-over-a-shared-terminal-device.md, Documentation/Planning/Decisions/README.md, Snip.slnx]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-276 — Port gdu's terminal UI into snip disk

## Goal

snip disk runs gdu 6.0.0's interactive terminal UI when standard output is a terminal (or with --interactive), instead of answering not yet ported.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md); its Go source at tag v6.0.0 may be read, and the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Today snip disk answers this through GduUnportedOptions (ADR-0132, BL-088): remove its line there when it is ported, and list the option in GduAiHelp. Scope: gdu's tview UI (internal/tui): browsing, sorting, deleting (--no-delete, trash), viewing files, spawning a shell, the mouse and the colour settings of the config file. The BCL has no terminal UI library: build what is needed by hand in its own Snip.Gdu.Tui.UnitLibrary (new-project skill), held to the same gates. Split it into smaller tasks first if it does not fit one run.

## Acceptance criteria

- [x] Snip.Gdu.Tui.UnitLibrary exists with its .UnitTests project, in Snip.slnx.
- [x] snip disk with standard output a terminal and no -n shows gdu's directory listing UI and quits on q, as the pinned gdu does.
- [x] GduUnportedOptions no longer refuses the terminal UI, and snip --ai-help describes it.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

Plan: gdu's UI does not fit one run. This task is the first slice: browsing, sorting, columns, ignoring, help, quitting with its question, the progress of a scan and stopping it, -f, and the options that shape them. The rest is BL-533 to BL-550; BL-534 (the seams key actions need) comes first, and after it most of them can run side by side.

touches widened, no task in Doing naming these files: the terminal device moves from Snip.Fzf.Terminal to Shared/TerminalDevices so that gdu may use it (ADR-0004, hence Directory.Build.props and the fzf library and tests); the command's environment, wiring and tests change with the UI; KeyActionCatalogue.cs is registered as a shared list file. BL-513 names the Decisions folder for its own ADR; this task only adds ADR-0196 and its index row.

Compared by hand with the pinned gdu in a Windows pseudo-terminal, same keys to both, text and styles: the same screens for listing, opening and leaving, every toggle and sort, narrow, -c -u -C, several roots, -C --si -M, -f (bad JSON, a directory), a file root, a missing root and long names. Known differences are in ADR-0196. The automated comparison is BL-533. The UI was not run on Linux or macOS.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Claimed for a subagent Criteria at claim: 22bb2c1d 71f4303b 190b163c 96de3cbe.
- 2026-12-22: Doing -> Done. snip disk shows gdu's terminal UI: browsing, sorting, columns, ignoring, help, scan progress and quitting; the other keys are BL-533 to BL-550
