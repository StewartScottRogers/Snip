---
id: BL-554
title: Port bat's builtin pager (--pager=builtin) at a terminal for snip view
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-293]
touches: [Original/Bat/Snip.Bat.UnitLibrary/Pager, Original/Bat/Snip.Bat.UnitTests/Pager, Original/Bat/Snip.Bat.UnitTests/BatCommandPagerTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-554 — Port bat's builtin pager (--pager=builtin) at a terminal for snip view

## Goal

snip view --paging=always --pager=builtin at a terminal shows its output in a pager that takes the keys bat 0.27.0's builtin pager takes.

## Context

bat's builtin pager is the minus crate (src/output.rs, BuiltinPager), with Home and End added. snip view answers exit 2 at a terminal today (PagedOutput.PrintToBuiltinPager, ADR-0198); without a terminal it already does what bat does. Confirm and record minus's licence before reading its source (ADR-0003). Shared/TerminalDevices has the terminal device snip fuzzy and snip disk use.

## Acceptance criteria

- [ ] snip view --paging=always --pager=builtin at a terminal pages with minus's default key bindings plus Home and End, pinned by unit tests over a fake terminal.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work more deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 17681d68 e2545c4f.
