---
id: BL-359
title: Add Snip.Fzf.Source: the incremental standard input reader
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Snip.slnx, Original/Fzf/Snip.Fzf.Source.UnitLibrary/Snip.Fzf.Source.UnitLibrary.csproj, Original/Fzf/Snip.Fzf.Source.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Source.UnitLibrary/Reading, Original/Fzf/Snip.Fzf.Source.UnitTests/Snip.Fzf.Source.UnitTests.csproj, Original/Fzf/Snip.Fzf.Source.UnitTests/Reading]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-359 — Add Snip.Fzf.Source: the incremental standard input reader

## Goal

`Original/Fzf/Snip.Fzf.Source.UnitLibrary` exists with `FzfStreamSource`, which reads candidates from a stream as they arrive, as chunks of records, so the finder can show and match them before input ends.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). Add the projects with `.claude/skills/new-project/SKILL.md` (references Snip.Fzf.Options only). Translate `src/reader.go`: newline or NUL (`--read0`) separators, a final record without a terminator, a CR before LF kept as fzf keeps it (measure), invalid UTF-8 kept as bytes, very long lines, `--sync` (hold all output until the stream ends), a signal when the stream ends so `--select-1`, `--exit-0` and the "loading" spinner know, and cancellation. The headless `FzfCandidateReader` in Snip.Fzf.Filter reads whole input and is not reused.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Source.UnitTests/Reading` pin chunking by size and by time, `--read0`, a missing final terminator, CRLF, invalid UTF-8, `--sync`, end-of-input signal and cancellation, using a stream that delivers bytes in scripted pieces.
- [x] `dotnet build Snip.Fzf.Source.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Source.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Source.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.IO.Stream`, `System.IO.Pipelines` is not needed, `System.Threading.Channels` for chunks, `System.Text.Encoding.UTF8`; the stream is injected so units use `MemoryStream`.

Delivered: `Reading/FzfReadSettings` (delimiter, Windows-only CR trim, `--sync` hold, chunk size 1,024 = fzf's `chunkSize`, publish interval 10 ms = `readerPollIntervalMin`; `FromOptions(options[, onWindows])`), `Reading/FzfRecordSplitter` (fzf's `Reader.feed` cutting, public so BL-361's command output can reuse it) and `Reading/FzfStreamSource` (`ReadToEndAsync`, `Chunks` channel, `EndOfInput`). Tests use `ScriptedStream` (pieces delivered by the test) and `ManualTimeProvider`; 37 tests, 100% line and branch.
Measured with fzf 0.76.0 (`-f ''`, Windows `fzf.exe` and Linux `fzf` in WSL): CR before LF dropped on Windows only, never under `--read0` nor from an unterminated last record; empty lines are records; last record without newline kept; invalid UTF-8 printed as U+FFFD (the items' decoding, so the reader keeps bytes); a 300,000-byte line is one record.
Decided: a CR LF split across two reads drops its CR (fzf keeps it, as it checks within one read only), so records never depend on read boundaries; recorded in the project's CLAUDE.md.
`FzfCandidateReader` (Snip.Fzf.Filter) is not reused: it is internal, reads the whole input at once, sits outside this task's touches, and drops the CR on every system - which differs from fzf off Windows, filed as BL-407. `--ansi` is not the reader's concern: `FzfItemStore.AppendChunk` builds items with it.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 9488e845 6c290f6d.
- 2026-12-18: Doing -> Done. FzfStreamSource reads standard input incrementally into chunks (size and time), with --read0, CR trim on Windows, --sync, EndOfInput and cancellation
