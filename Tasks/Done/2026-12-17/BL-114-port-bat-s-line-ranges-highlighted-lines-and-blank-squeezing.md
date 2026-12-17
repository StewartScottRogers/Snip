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
completed: 2026-12-17
---
# BL-114 — Port bat's line ranges, highlighted lines and blank squeezing into Snip.Bat.Paging

## Goal

Snip.Bat.Paging selects lines by bat 0.27.0's --line-range and --highlight-line rules and squeezes blank runs as -s and --squeeze-limit do.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 may be read and translated, but its bundled syntaxes and themes only after each one's licence is recorded (ADR-0044). The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). Translate src/line_range.rs and the squeeze logic in src/printer.rs. Range syntax N, N:M, N:, :M, N:+K, several -r united; a bad range is a runtime error, exit 1 (Bat.md: -r x gives [bat error]: invalid digit found in string). Put the code in the Ranges subfolder of the project and its tests in the Ranges subfolder of the tests, so the content task beside it runs in parallel.

## Acceptance criteria

- [x] Every range form bat 0.27.0 accepts parses to the lines Bat.md's Plain output table shows (-r 1:1 -r 5, -r 2:), and each malformed form gives bat's exact message, pinned by unit tests.
- [x] -s squeezes s.txt to a, blank, b<TAB>c, and --squeeze-limit N keeps N blank lines, pinned by unit tests measured against bat 0.27.0.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Paging.UnitLibrary passes every gate.

## Notes

- Translated from bat v0.27.0 `src/line_range.rs` (LineRange, LineRanges, RangeCheckResult, MaxBufferedLineNumber, HighlightedLineRanges), the read-ahead loop of `Controller::print_file_ranges` (`src/controller.rs`) and the squeeze check of both printers (`src/printer.rs`), all in `Original/Bat/Snip.Bat.Paging.UnitLibrary/Ranges`; tests in `Snip.Bat.Paging.UnitTests/Ranges` (127 tests).
- Measured with the pinned bat 0.27.0 binary: every accepted form (N, N:M, N:, :M, -N:, :-M, N:+K, N:-K, N::C, N:M:C, +N, 0, M<N gives nothing) and 31 malformed forms with their exact messages (Rust usize parse texts, "Empty line range", "Invalid character after +/-", the N::C and N:M:C texts, too many colons). bat stops at the first line past every range, so `-r :-8 -r 9` on ten lines prints only 1 and 2; pinned as bat does it.
- Squeeze: `-s` on s.txt gives a, blank, b<TAB>c; `--squeeze-limit 0/1/2/5` keep 0/1/2/3 blanks; `--squeeze-limit` without `-s` does nothing; `\r\n` lines are blank, a space line is not. bat's plain printer counts out-of-range blank lines too (`-s -r 3:` on a,blank,blank,b prints only b), its decorated printer does not; `BlankLineSqueezer` leaves which lines to feed it to the caller and says so.
- Choices (sensible defaults, no ADR needed): the walker is generic over the line type with an optional predicate for `-b`'s unnumbered blank lines, so the content task and the hub choose how lines are held (UTF-16 inputs decide blankness after decoding); parse errors return bat's message without the `[bat error]: ` prefix, which the hub adds with exit 1. Option parsing of `--squeeze-limit` (clap, exit 2) belongs to BL-113.
- Fast tests green on Windows (45 test projects); all tests are in-memory strings and bytes, so platform-neutral. Measure-CodeQuality.ps1 -Library Snip.Bat.Paging.UnitLibrary: 100% line, 100% branch, max complexity 10, 0 failing members.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 7fc3ae85 f2a76817 3cec8ce9.
- 2026-12-17: Doing -> Done. Snip.Bat.Paging parses every bat 0.27.0 -r/-H range form with bat's messages, walks lines by range and squeezes blank runs for -s/--squeeze-limit
