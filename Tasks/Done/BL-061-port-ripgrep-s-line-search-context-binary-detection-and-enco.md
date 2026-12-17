---
id: BL-061
title: Port ripgrep's line search, context, binary detection and encodings into Snip.Ripgrep.Searcher
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-060]
touches: [Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary/Search, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary/Snip.Ripgrep.Searcher.UnitLibrary.csproj, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests/Search]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-061 — Port ripgrep's line search, context, binary detection and encodings into Snip.Ripgrep.Searcher

## Goal

Snip.Ripgrep.Searcher searches a byte stream line by line with the Matcher: context lines (-A, -B, -C, --passthru), -m, --stop-on-nonmatch, binary detection (implicit skip, --binary, -a), -E encodings with BOM sniffing, and --max-bytes.

## Context

Measured in Documentation/Product/Upstreams/Ripgrep.md: a NUL byte makes a file binary; --binary reports `binary file matches (found "\0" byte around offset 3)`; -a searches it as text. ripgrep source: crates/searcher (MIT). Emit match and context records; the adapter to the Printer's own records is BL-066's.

## Acceptance criteria

- [x] Unit tests cover each behaviour named in the goal against output measured with rg 16.0.0, including the binary offset for a NUL at offset 3.
- [x] UTF-16LE and UTF-16BE files with a BOM are searched as text, and -E with an unknown encoding gives rg 16.0.0's error text, in unit tests.
- [x] The library meets the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30 (Measure-CodeQuality.ps1).

## Notes

- Added Snip.Ripgrep.Searcher.UnitLibrary.csproj to touches: the searcher needs a ProjectReference to Snip.Ripgrep.Matcher.UnitLibrary (same upstream); no task in Doing on origin/work/dark-factory names it.
- Design and measurements in ADR-0035: `LineSearcher.Search(Stream)` returns lazy `SearchEvent`s (Match, Context, ContextBreak, BinaryData) in ripgrep's sink order; `LineReader` reads 64 KiB buffers and looks for a NUL in each read (Quit, Convert, None, plus `DetectBinaryInFirstBufferOnly` for the memory-mapped explicit-file case); `SearchInput` applies --max-bytes, BOM sniffing (a BOM overrides -E except `none`) and transcoding to UTF-8 with BCL encodings (CodePagesEncodingProvider); `SearchEncoding.FromLabel` reads WHATWG labels and throws `UnknownEncodingException` with rg's text.
- Measured with the pinned rg 16.0.0: context, --passthru, -m with after-context (selected lines stay matches except under --passthru), --stop-on-nonmatch, --max-bytes 0/12/14, NUL offsets 3, 9 and 70012 in quit, convert and mmap modes, UTF-16LE/BE BOM files (offset 3), -E latin1, utf-16le, none, bogus, replacement.
- The binary message text stays with the printer (ADR-0033); which BinaryDetection a file gets is BL-066's wiring.
- Filed BL-081 for ISO-8859-10, -14, -16 and x-user-defined, which .NET has no decoder for.
- Quality: Snip.Ripgrep.Searcher.UnitLibrary 100% line, 100% branch, worst CRAP 10, no failing member. CI on Linux and macOS: the tests use in-memory streams only, no paths or OS text, so they are platform-neutral.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 9081bf2e 6caf427c 5970ef41.
- 2026-12-17: Doing -> Done. Snip.Ripgrep.Searcher searches streams line by line with context, -m, --passthru, --stop-on-nonmatch, binary detection, -E encodings with BOM sniffing and --max-bytes
