---
id: BL-556
title: Leave snip view's [bat error] and [bat warning] uncoloured when NO_COLOR is set
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-293]
touches: [Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-556 — Leave snip view's [bat error] and [bat warning] uncoloured when NO_COLOR is set

## Goal

With NO_COLOR set to anything but nothing, snip view writes its [bat error] and [bat warning] prefixes without colour, as bat 0.27.0 does.

## Context

Found in BL-293 and measured: NO_COLOR=1 bat --paging=always --pager nosuch a.txt writes a plain [bat warning]. BatErrorException.Write and WriteWarning always colour the prefix; bat's paint_prefix is in src/error.rs. ThemeSelector's warnings go through a writer of their own, so check them too.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only the colour of a prefix on standard error differs. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Unit tests pin an error, a pager warning and an unknown-theme warning with NO_COLOR set, empty and not set, as the pinned bat writes them.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.UnitLibrary passes every gate.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only the colour of a prefix on standard error differs.
