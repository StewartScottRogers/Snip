---
id: BL-114
title: Port bat's line ranges, highlighted lines and blank squeezing into Snip.Bat.Paging
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.Paging.UnitLibrary/Ranges, Original/Bat/Snip.Bat.Paging.UnitTests/Ranges]
requirement: none
created: 2026-12-17
completed:
---
# BL-114 — Port bat's line ranges, highlighted lines and blank squeezing into Snip.Bat.Paging

## Goal

Snip.Bat.Paging selects lines by bat 0.27.0's --line-range and --highlight-line rules and squeezes blank runs as -s and --squeeze-limit do.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 may be read and translated, but its bundled syntaxes and themes only after each one's licence is recorded (ADR-0044). The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). Translate src/line_range.rs and the squeeze logic in src/printer.rs. Range syntax N, N:M, N:, :M, N:+K, several -r united; a bad range is a runtime error, exit 1 (Bat.md: -r x gives [bat error]: invalid digit found in string). Put the code in the Ranges subfolder of the project and its tests in the Ranges subfolder of the tests, so the content task beside it runs in parallel.

## Acceptance criteria

- [ ] Every range form bat 0.27.0 accepts parses to the lines Bat.md's Plain output table shows (-r 1:1 -r 5, -r 2:), and each malformed form gives bat's exact message, pinned by unit tests.
- [ ] -s squeezes s.txt to a, blank, b<TAB>c, and --squeeze-limit N keeps N blank lines, pinned by unit tests measured against bat 0.27.0.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Paging.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 7fc3ae85 f2a76817 3cec8ce9.
