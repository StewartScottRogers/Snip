---
id: BL-780
title: Break lines in snip disk's dialogs and in scripts without listed classes where gdu does
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Screen/StyledText.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/Screen/StyledTextTests.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Viewing/Wrapping, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Viewing/Wrapping]
requirement: none
created: 2026-12-23
completed:
---
# BL-780 — Break lines in snip disk's dialogs and in scripts without listed classes where gdu does

## Goal

Dialog texts, and viewed files in scripts such as Thai and Hangul, end their rows in `snip disk` where they do in gdu 6.0.0.

## Context

Follows BL-540 (ADR-0313). gdu breaks `open Z:\dir\file` after `Z:`, `snip disk`'s dialogs before `Z:`: `StyledText.Wrap` breaks at spaces only, while the viewer's `LineBreakFinder` has the rules of uniseg v0.4.7 (MIT). `LineBreakClasses` guesses the class of a character it does not list from its general category and width; the exact classes are in Unicode 15.0's LineBreak.txt.

## Acceptance criteria

- [ ] Tests pin the rows of a dialog with a long Windows path, and of viewed Thai and Hangul text, as measured from the pinned gdu.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
