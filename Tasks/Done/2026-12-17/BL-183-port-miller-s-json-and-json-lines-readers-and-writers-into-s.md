---
id: BL-183
title: Port Miller's JSON and JSON Lines readers and writers into Snip.Miller.Formats
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-180]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Json, Original/Miller/Snip.Miller.Formats.UnitTests/Json]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-183 — Port Miller's JSON and JSON Lines readers and writers into Snip.Miller.Formats

## Goal

Snip.Miller.Formats reads and writes JSON and JSON Lines byte for byte as mlr 6.24.0 does.

## Context

Split from BL-168. Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027): its Go source at tag v6.24.0 (pkg/input, pkg/output) may be read and translated; the pinned mlr 6.24.0 binary (Get-UpstreamBinaries.ps1, mlr.exe) decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts; values and records come from Snip.Miller.Records (project reference). Bytes in and out through streams; no File access in units. Each format lives in its own subfolder of Snip.Miller.Formats.UnitLibrary and Snip.Miller.Formats.UnitTests so sibling tasks never touch the same file. Build on BL-180's seams. Hand-built JSON parser and writer (no System.Text.Json number reformatting where Miller keeps the original text). Cover vertical vs single-line output (--jvstack, --no-jvstack), --jlistwrap / --no-jlistwrap, nested maps and arrays, string escaping, and Miller's invalid JSON message.

## Acceptance criteria

- [x] JSON and JSON Lines each read and write the fixtures of their unit tests byte for byte as mlr 6.24.0 does, measured with the pinned binary.
- [x] --jvstack, --no-jvstack, --jlistwrap and --no-jlistwrap each have a unit test with mlr 6.24.0's measured output.
- [x] Invalid JSON input gives Miller's message as in Miller.md's Errors table, pinned by a unit test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

- Plan: hand-built JSON parser (`JsonValueParser`) and writer (`JsonValueWriter`) in `Json/`; `JsonRecordReader` and `JsonLinesRecordReader` (one grammar, measured), `JsonRecordWriter` (--jvstack, --jlistwrap, --jvquoteall through `JsonWriterOptions`), `JsonLinesRecordWriter`. Decisions in ADR-0099.
- Measured with mlr 6.24.0 (pinned binary): value types, Go-scanner error messages (premature EOF against unexpected EOF, quoteChar of the first UTF-8 byte), the unmillerable-JSON type names, the stacked layout, number rewriting (0x1F -> 31, .5 -> 0.5), list wrap with no records (`[` `]` only after a top-level array), comment lines (CRLF passed as LF), --ojsonl ignoring --jvstack and --jlistwrap.
- Default taken: JSON null is one shared string value `JsonNull.Value` (prints `null` everywhere, unquoted in JSON) because `MillerValueKind` has no null and Snip.Miller.Records is outside touches; typeof says `string` until Records gains a null kind (ADR-0099).
- Default taken: the writer learns whether the input held a top-level array through a shared `JsonListInput` the command layer gives both reader and writer.
- Every test is in-memory text and platform-neutral; no differential case added (snip data is not wired to these formats yet).
- Gates: dotnet build clean, fast tests green (Snip.Miller.Formats.UnitTests 265 passed), Measure-CodeQuality -Library Snip.Miller.Formats.UnitLibrary: 100% line, 100% branch, 0 failing members, worst CRAP 10.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: dc17f0ac c0386709 9a3e5417 960668a0.
- 2026-12-17: Doing -> Done. Snip.Miller.Formats reads and writes JSON and JSON Lines as mlr 6.24.0 does
