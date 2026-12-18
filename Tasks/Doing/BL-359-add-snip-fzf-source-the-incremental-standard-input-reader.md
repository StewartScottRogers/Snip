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
completed:
---
# BL-359 — Add Snip.Fzf.Source: the incremental standard input reader

## Goal

`Original/Fzf/Snip.Fzf.Source.UnitLibrary` exists with `FzfStreamSource`, which reads candidates from a stream as they arrive, as chunks of records, so the finder can show and match them before input ends.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). Add the projects with `.claude/skills/new-project/SKILL.md` (references Snip.Fzf.Options only). Translate `src/reader.go`: newline or NUL (`--read0`) separators, a final record without a terminator, a CR before LF kept as fzf keeps it (measure), invalid UTF-8 kept as bytes, very long lines, `--sync` (hold all output until the stream ends), a signal when the stream ends so `--select-1`, `--exit-0` and the "loading" spinner know, and cancellation. The headless `FzfCandidateReader` in Snip.Fzf.Filter reads whole input and is not reused.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Source.UnitTests/Reading` pin chunking by size and by time, `--read0`, a missing final terminator, CRLF, invalid UTF-8, `--sync`, end-of-input signal and cancellation, using a stream that delivers bytes in scripted pieces.
- [ ] `dotnet build Snip.Fzf.Source.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Source.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Source.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.IO.Stream`, `System.IO.Pipelines` is not needed, `System.Threading.Channels` for chunks, `System.Text.Encoding.UTF8`; the stream is injected so units use `MemoryStream`.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 9488e845 6c290f6d.
