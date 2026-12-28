---
id: BL-548
title: Port gdu's --collapse-path and --browse-parent-dirs into snip disk's terminal UI
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-534]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Listing, Original/Gdu/Snip.Gdu.Tui.UnitTests/Listing, Original/Gdu/Snip.Gdu.UnitLibrary/GduUnportedOptions.cs, Original/Gdu/Snip.Gdu.UnitTests/GduUnportedOptionsTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Loading/ParentDirectoryLoad.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Loading/ParentDirectoryLoadTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-548 — Port gdu's --collapse-path and --browse-parent-dirs into snip disk's terminal UI

## Goal

A chain of single directories is one row under --collapse-path, and --browse-parent-dirs goes above the scanned root, as in gdu 6.0.0.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text.

## Acceptance criteria

- [ ] Tests pin a collapsed row, opening and leaving it, and going above the root.
- [ ] GduUnportedOptions no longer refuses either option.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 73b87130 12db8052 96de3cbe.
