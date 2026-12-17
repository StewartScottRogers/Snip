---
id: BL-115
title: Port bat's -A notation, binary detection, tabs and ANSI stripping into Snip.Bat.Paging
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.Paging.UnitLibrary/Content, Original/Bat/Snip.Bat.Paging.UnitTests/Content]
requirement: none
created: 2026-12-17
completed:
---
# BL-115 — Port bat's -A notation, binary detection, tabs and ANSI stripping into Snip.Bat.Paging

## Goal

Snip.Bat.Paging turns input bytes into output lines as bat 0.27.0 does: --show-all with --nonprintable-notation, --binary, --tabs expansion, --strip-ansi and --sanitize, and the pass-through of undecorated output.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 may be read and translated, but its bundled syntaxes and themes only after each one's licence is recorded (ADR-0044). The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). Translate src/preprocessor.rs and the content-type check bat uses (content_inspector: a NUL byte in the first 1024 bytes means binary; UTF-16 BOMs decoded). Bat.md: -A s.txt draws line feeds as U+240A and a tab as a box-drawing arrow to the tab width; undecorated output keeps tabs and binary bytes as they are; with decorations tabs expand to 4. Put the code in the Content subfolder of the project and its tests in Content of the tests, so the ranges task beside it runs in parallel.

## Acceptance criteria

- [ ] -A in both notations (unicode and caret) renders every control byte, tab, line feed and carriage return as bat 0.27.0 does, pinned by unit tests on bytes measured from the binary.
- [ ] Binary detection and --binary no-printing/as-text, --tabs N, --strip-ansi and --sanitize match bat 0.27.0 on measured fixtures, pinned by unit tests.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Paging.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 26288dad 3753eba0 3cec8ce9.
