---
id: BL-180
title: Lay Snip.Miller.Formats' reader and writer seams, separators and comments, with DKVP and NIDX
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Snip.Miller.Formats.UnitLibrary.csproj, Original/Miller/Snip.Miller.Formats.UnitLibrary/Abstractions, Original/Miller/Snip.Miller.Formats.UnitLibrary/Dkvp, Original/Miller/Snip.Miller.Formats.UnitLibrary/Nidx, Original/Miller/Snip.Miller.Formats.UnitTests/Abstractions, Original/Miller/Snip.Miller.Formats.UnitTests/Dkvp, Original/Miller/Snip.Miller.Formats.UnitTests/Nidx]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-180 — Lay Snip.Miller.Formats' reader and writer seams, separators and comments, with DKVP and NIDX

## Goal

Snip.Miller.Formats has its record reader and writer seams, its separator and comment options, and reads and writes DKVP and NIDX byte for byte as mlr 6.24.0 does.

## Context

Split from BL-168. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027): its Go source at tag v6.24.0 (pkg/input, pkg/output) may be read and translated; the pinned mlr 6.24.0 binary (Get-UpstreamBinaries.ps1, mlr.exe) decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts; values and records come from Snip.Miller.Records (project reference). Bytes in and out through streams; no File access in units. Each format lives in its own subfolder of Snip.Miller.Formats.UnitLibrary and Snip.Miller.Formats.UnitTests so sibling tasks never touch the same file. Add the Snip.Miller.Records project reference; in Abstractions/ put the reader and writer interfaces the other formats implement, the reader and writer options (--ifs/--ofs/--ips/--ops/--irs/--ors, --repifs, --ifs-regex, --ips-regex, named separators such as comma, tab, space, semicolon, pipe, and each format's default separators) and comment handling (--pass-comments, --skip-comments, --pass-comments-with, --skip-comments-with), shared by every format.

## Acceptance criteria

- [x] DKVP and NIDX each read and write the fixtures of their unit tests byte for byte as mlr 6.24.0 does, measured with the pinned binary.
- [x] The separator flags (including --repifs, --ifs-regex and the named separators) and the comment flags each have a unit test with mlr 6.24.0's measured output.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

- Plan: Abstractions/ holds IRecordReader (TextReader in, passed comments to a TextWriter, records out lazily), IRecordWriter (WriteRecord, EndOfStream), RecordReaderOptions/RecordWriterOptions (resolved separators, null = format default), FormatSeparatorDefaults, SeparatorNames (28 names, backslash escapes, regex names spaces/tabs/whitespace), CommentHandling, MillerFormatException (message = mlr's stderr line), and internal helpers (GoRegex, SeparatorSplitter, RecordTextSplitter, ReaderSettings, LineRecordReader, WriterSeparators) the sibling formats reuse. Dkvp/ and Nidx/ each hold a Format (defaults), RecordReader and RecordWriter. Decisions recorded in ADR-0081.
- Measured with the pinned mlr 6.24.0 before pinning: empty line = empty record; CR dropped before LF but kept on an unterminated last line; custom --irs splits exactly, empty last piece dropped; --irs '' is "mlr: empty IRS"; DKVP skips empty fields but counts their positions for positional names; repeated names get _2/_3 (a_2 taken gives a_2_2); --no-dedupe-field-names overwrites in place; regex beats literal in any flag order; Go's empty-match split rules; --ifs/--ips '' split between characters; NIDX default is regex ([ \t])+, but any --ifs or --repifs makes it literal; spaces/tabs/whitespace are literal for --ifs; comments match at line start only and are passed with LF whatever --ors; a BOM stays in the first DKVP name; escapes decoded one by one, unknown ones literal, octal keeps its low byte.
- Kept difference (ADR-0081): an escape for a single byte >= 0x80 (\xe9, \377) gives that code point in UTF-8 where mlr writes the raw byte.
- Filed BL-232: Go's messages for the separator regex errors not yet mapped (four are).
- Results: Snip.Miller.Formats.UnitTests 146 passed; Measure-CodeQuality -Library Snip.Miller.Formats.UnitLibrary: 100% line, 100% branch, max complexity 10, 0 failing members; full fast tests green; dotnet build clean. Tests use in-memory strings only, no paths or OS text, so they are platform-neutral.
- Flag parsing (mapping --ifs etc. onto these options) belongs to Snip.Miller.Options and BL-187; the unit tests set the options as the flags would, through SeparatorNames.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 76d3b129 c1293b3e 960668a0.
- 2026-12-17: Doing -> Done. Snip.Miller.Formats has its reader/writer seams, separator and comment options, and reads and writes DKVP and NIDX as mlr 6.24.0 does
