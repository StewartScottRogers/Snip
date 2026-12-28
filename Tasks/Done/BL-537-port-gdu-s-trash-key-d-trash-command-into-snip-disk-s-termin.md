---
id: BL-537
title: Port gdu's trash key (D, --trash-command) into snip disk's terminal UI
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-536]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Trash, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Trash, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/KeyActionCatalogue.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Deletion, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Snip.Gdu.Tui.UnitLibrary.csproj, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GoQuote.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduMarkedItemScreenDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0545-snip-disk-moves-to-the-trash-as-gdu-does-and-never-removes-what-it-did-not-put-there.md]
requirement: none
created: 2026-12-22
completed: 2026-12-27
---
# BL-537 — Port gdu's trash key (D, --trash-command) into snip disk's terminal UI

## Goal

D moves the selected item to the trash as gdu 6.0.0 does, through --trash-command when it is given.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. No test may delete, move or run anything outside a temporary folder it made; unit tests use a fake file system. gdu sets GDU_TRASH_PATH for the command it runs. What the base class library cannot do on a platform answers with a message, never a delete.

## Acceptance criteria

- [x] Tests pin the command line and GDU_TRASH_PATH given to a --trash-command, and the message when moving to the trash fails, with the item still listed.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- Plan: `Actions/Trash` holds the ways to trash; the question, checks and state are `DeletionAction`'s (ADR-0204 said so), so `touches` was widened to it. `GoQuote` became public for gdu's `%q`, and the conformance screen test got the `D` cases. No other task in Doing named these files.
- Measured gdu 6.0.0: on Windows `D` only says there is no trash. ADR-0545 has the rest.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 9fb2cb52 96de3cbe.
- 2026-12-27: Doing -> Done. snip disk's D moves to the trash as gdu does: --trash-command, the FreeDesktop trash, /usr/bin/trash on macOS, and gdu's message on Windows
