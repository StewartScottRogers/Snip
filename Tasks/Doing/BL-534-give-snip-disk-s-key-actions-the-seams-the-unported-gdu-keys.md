---
id: BL-534
title: Give snip disk's key actions the seams the unported gdu keys need
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/TuiSession.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/GduTui.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/GduTuiOptions.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/GduTuiOutcome.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/TuiMachine.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/IKeyAction.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Terminal, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Input, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Widgets/TextField.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/TuiSessionTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/GduTuiTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Terminal, Original/Gdu/Snip.Gdu.Tui.UnitTests/Input, Original/Gdu/Snip.Gdu.Tui.UnitTests/Widgets/TextFieldTests.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduTuiRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Original/Gdu/Snip.Gdu.UnitTests/GduTuiRunTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-534 — Give snip disk's key actions the seams the unported gdu keys need

## Goal

An action in Snip.Gdu.Tui/Actions can open a page, ask a question, read a line of text, give the terminal to a child process and take it back, replace the tree listed, and add text printed after quitting, so each remaining gdu key is a task that changes only its own files.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. Every other key task depends on this one and would otherwise change TuiSession, GduTuiOptions, GduTuiRun and GduAiHelp at the same time. Pass every UI option through GduTuiOptions now (--no-delete, --no-view-file, --no-spawn-shell, --shell, --trash-command, the scan as a function to run again), and make the not-yet-ported list in GduAiHelp come from HelpLines so that a key task need not edit it. The key decoder does not yet know Ctrl+Z, backspace or delete.

## Acceptance criteria

- [ ] Tests show an action opening and closing a page, asking a question, reading a text, running a child process seam with the terminal restored before it and taken again after it, and adding a line printed after quitting.
- [ ] snip --ai-help lists the keys not yet ported from HelpLines, and a test pins that a key in KeyActionCatalogue is not among them.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: f8fe3b64 f0d9b4c2 96de3cbe.
