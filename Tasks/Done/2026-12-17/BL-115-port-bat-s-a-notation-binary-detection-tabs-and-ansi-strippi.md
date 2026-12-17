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
completed: 2026-12-17
---
# BL-115 — Port bat's -A notation, binary detection, tabs and ANSI stripping into Snip.Bat.Paging

## Goal

Snip.Bat.Paging turns input bytes into output lines as bat 0.27.0 does: --show-all with --nonprintable-notation, --binary, --tabs expansion, --strip-ansi and --sanitize, and the pass-through of undecorated output.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 may be read and translated, but its bundled syntaxes and themes only after each one's licence is recorded (ADR-0044). The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). Translate src/preprocessor.rs and the content-type check bat uses (content_inspector: a NUL byte in the first 1024 bytes means binary; UTF-16 BOMs decoded). Bat.md: -A s.txt draws line feeds as U+240A and a tab as a box-drawing arrow to the tab width; undecorated output keeps tabs and binary bytes as they are; with decorations tabs expand to 4. Put the code in the Content subfolder of the project and its tests in Content of the tests, so the ranges task beside it runs in parallel.

## Acceptance criteria

- [x] -A in both notations (unicode and caret) renders every control byte, tab, line feed and carriage return as bat 0.27.0 does, pinned by unit tests on bytes measured from the binary.
- [x] Binary detection and --binary no-printing/as-text, --tabs N, --strip-ansi and --sanitize match bat 0.27.0 on measured fixtures, pinned by unit tests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Paging.UnitLibrary passes every gate.

## Notes

- Read bat v0.27.0's src/preprocessor.rs, src/vscreen.rs (EscapeSequenceOffsetsIterator), src/input.rs and src/printer.rs; measured every expected byte with the pinned bat.exe (0.27.0, a1a7917) on fixtures for -A in both notations and --tabs 0/4/8, binary with NUL at byte 1023 and 1024, %PDF and zip signatures, UTF-8/16/32 BOMs, --binary, --strip-ansi (plain and decorated), --sanitize, and escape sequence edge cases (8-bit C1, unfinished CSI/OSC/nF, ESC + emoji).
- Code is in Content/ of Snip.Bat.Paging.UnitLibrary: ContentInspector, ContentLines, LineDecoder, NonprintableRenderer, EscapeSequenceScanner, AnsiStripper, TabExpander, ContentSanitizer, StripAnsiResolver, PlainLineRenderer (bat's SimplePrinter) and DecoratedLineContent (the content half of InteractivePrinter). Decisions in ADR-0063.
- Measured: undecorated output ignores --strip-ansi and keeps tabs and binary bytes (SimplePrinter); --strip-ansi defaults to never; sanitize wins over strip-ansi; -A's tab drawing resets its column after each tab, as bat's does.
- Left to the printer and command-line tasks: the "[bat warning]: Binary content from ..." line (bat writes it to stdout in the header slot), vscreen's re-emission of active ANSI attributes in decorated output, and resolving --sanitize=auto and the default tab width.
- Measure-CodeQuality.ps1 -Library Snip.Bat.Paging.UnitLibrary: 100% line, 100% branch, worst CRAP 10, 0 failing. dotnet build clean; fast tests green (109 in Snip.Bat.Paging.UnitTests). The tests use in-memory bytes and strings only, so they are platform-neutral (the CI-on-every-platform part is met by that).

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 26288dad 3753eba0 3cec8ce9.
- 2026-12-17: Doing -> Done. Snip.Bat.Paging renders -A in both notations, detects binary content, expands tabs, strips ANSI and sanitizes as bat 0.27.0 does
