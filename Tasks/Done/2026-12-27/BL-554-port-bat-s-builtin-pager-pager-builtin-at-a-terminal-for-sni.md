---
id: BL-554
title: Port bat's builtin pager (--pager=builtin) at a terminal for snip view
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-293]
touches: [Original/Bat/Snip.Bat.UnitLibrary/Pager, Original/Bat/Snip.Bat.UnitTests/Pager, Original/Bat/Snip.Bat.UnitTests/BatCommandPagerTests.cs, Original/Bat/Snip.Bat.UnitTests/BatCommandTerminalTests.cs, Original/Bat/Snip.Bat.UnitTests/BatAcknowledgementsTests.cs, Original/Bat/Snip.Bat.UnitLibrary/BatAiHelp.cs, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md, Original/Bat/Snip.Bat.UnitLibrary/Assets/Crates, THIRD-PARTY-NOTICES.txt, Documentation/Product/Upstreams/Bat.md, Documentation/Planning/Decisions, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-22
completed: 2026-12-27
---
# BL-554 — Port bat's builtin pager (--pager=builtin) at a terminal for snip view

## Goal

snip view --paging=always --pager=builtin at a terminal shows its output in a pager that takes the keys bat 0.27.0's builtin pager takes.

## Context

bat's builtin pager is the minus crate (src/output.rs, BuiltinPager), with Home and End added. snip view answers exit 2 at a terminal today (PagedOutput.PrintToBuiltinPager, ADR-0198); without a terminal it already does what bat does. Confirm and record minus's licence before reading its source (ADR-0003). Shared/TerminalDevices has the terminal device snip fuzzy and snip disk use.

## Acceptance criteria

- [x] snip view --paging=always --pager=builtin at a terminal pages with minus's default key bindings plus Home and End, pinned by unit tests over a fake terminal.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.UnitLibrary passes every gate.

## Notes

- `touches` widened while porting: the licence record and notice minus needs, `--ai-help`, the library's CLAUDE.md, ADR-0535 and the two tests that expected the old exit 2. No other task in Doing names them (the two shared lists are `merge=union`).
- minus 5.7.2 is MIT OR Apache-2.0, recorded in Bat.md before its source was read.
- Not tried at a real terminal: none is open to the factory.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work more deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 17681d68 e2545c4f.
- 2026-12-27: Doing -> Done. snip view ports bat's builtin pager from minus 5.7.2 (ADR-0535); keys pinned over a fake terminal, not tried at a real one
