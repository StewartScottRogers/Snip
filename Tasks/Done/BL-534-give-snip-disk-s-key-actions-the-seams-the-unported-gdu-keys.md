---
id: BL-534
title: Give snip disk's key actions the seams the unported gdu keys need
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/TuiSession.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/GduTui.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/GduTuiOptions.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/GduTuiOutcome.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/TuiMachine.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/IKeyAction.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Terminal, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Input, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Widgets/TextField.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/TuiSessionTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/GduTuiTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Terminal, Original/Gdu/Snip.Gdu.Tui.UnitTests/Input, Original/Gdu/Snip.Gdu.Tui.UnitTests/Widgets/TextFieldTests.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduTuiRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Original/Gdu/Snip.Gdu.UnitTests/GduTuiRunTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/GduTuiKeys.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/QuitQuestionText.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/HelpLine.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/KeyActionCatalogue.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Listing/DirectoryBrowser.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Listing/ListingView.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Processes, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Screen/ScreenBuffer.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Screen/ScreenWriter.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Widgets, Original/Gdu/Snip.Gdu.Tui.UnitTests, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduTimeFilterText.cs, Original/Gdu/Snip.Gdu.UnitTests, Documentation/Planning/Decisions/ADR-0197-gdu-s-key-actions-act-through-the-session-s-seams.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-22
completed: 2026-12-22
---
# BL-534 — Give snip disk's key actions the seams the unported gdu keys need

## Goal

An action in Snip.Gdu.Tui/Actions can open a page, ask a question, read a line of text, give the terminal to a child process and take it back, replace the tree listed, and add text printed after quitting, so each remaining gdu key is a task that changes only its own files.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. Every other key task depends on this one and would otherwise change TuiSession, GduTuiOptions, GduTuiRun and GduAiHelp at the same time. Pass every UI option through GduTuiOptions now (--no-delete, --no-view-file, --no-spawn-shell, --shell, --trash-command, the scan as a function to run again), and make the not-yet-ported list in GduAiHelp come from HelpLines so that a key task need not edit it. The key decoder does not yet know Ctrl+Z, backspace or delete.

## Acceptance criteria

- [x] Tests show an action opening and closing a page, asking a question, reading a text, running a child process seam with the terminal restored before it and taken again after it, and adding a line printed after quitting.
- [x] snip --ai-help lists the keys not yet ported from HelpLines, and a test pins that a key in KeyActionCatalogue is not among them.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- `touches` was widened (no other task in Doing names these): a page now says whether a key was its own, so every widget
  changed; the text field shows the terminal's cursor, which the screen draws; marks, listing again and replacing the
  listed directory sit in DirectoryBrowser so that BL-536, BL-538 and BL-539 need not add them; the scan function comes
  from GduDiskRun; the footer names the time filter; the seams are recorded in ADR-0197.
- The seams are listed in Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md under "Adding a key".
- The child process seam was also run in a real pseudo-terminal with a temporary key, since removed: a shell started and
  ended with exit 3, a program was missing, one ran away from the terminal, and Q printed the added lines and the path.
- A deletion in the background (BL-536) has no status line in ListingView yet; that task adds it.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: f8fe3b64 f0d9b4c2 96de3cbe.
- 2026-12-22: Doing -> Done. Seams in TuiSession (ADR-0197); 100 fast test assemblies, 58 gdu differential tests and every quality gate pass.
