---
id: BL-354
title: Add Snip.Fzf.Session: the finder's items and their display text
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-393, BL-389]
touches: [Snip.slnx, Original/Fzf/Snip.Fzf.Session.UnitLibrary/Snip.Fzf.Session.UnitLibrary.csproj, Original/Fzf/Snip.Fzf.Session.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Session.UnitLibrary/Items, Original/Fzf/Snip.Fzf.Session.UnitTests/Snip.Fzf.Session.UnitTests.csproj, Original/Fzf/Snip.Fzf.Session.UnitTests/Items]
requirement: none
created: 2026-12-18
completed:
---
# BL-354 — Add Snip.Fzf.Session: the finder's items and their display text

## Goal

`Original/Fzf/Snip.Fzf.Session.UnitLibrary` exists, with `FzfItemStore`: an append-only, thread-safe list of candidates for the live finder, each `FzfSessionItem` carrying its index, the original text, the match text after `--with-nth`, the `--ansi`-stripped text and its ANSI spans, and what `--accept-nth` prints.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). Add the projects with `.claude/skills/new-project/SKILL.md` (register in `Snip.slnx`; references Snip.Fzf.Options, Query, Algorithm and Filter only, not another upstream). The headless `FzfFilterItem.Create` (made public by BL-393) already builds match and printed text for `--filter`; reuse it and add what the screen needs: the ANSI spans kept for drawing (as the original text with colour codes, parsed later by the renderer), `--header-lines` held apart as the header, `--tac`, `--tail` limiting, `--read0` records with embedded newlines (multi-line items), tab expansion is the renderer's. Items arrive in chunks while the finder runs; readers take a stable snapshot (a count) so a match run never sees a half-added chunk (fzf's `ChunkList`, `src/chunklist.go`).

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Session.UnitTests/Items` pin: indices and order, `--with-nth` match text, `--ansi` stripping with spans kept, `--header-lines` separation, `--tail`, a multi-line `--read0` item, and a snapshot taken before an append not seeing it.
- [ ] A concurrency test appends from one task while another snapshots repeatedly and never observes a torn chunk.
- [ ] `dotnet build Snip.Fzf.Session.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Session.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Session.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Collections.Immutable`, `System.Text.Rune`, `System.Text.StringBuilder`; no I/O. The item and cursor rules are fzf's own behaviour, hand-built.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: c6f0b3ad dc127d6b ecd494a0.
