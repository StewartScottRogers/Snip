---
id: BL-355
title: Add the finder's query editor to Snip.Fzf.Session: text buffer, cursor and word motions
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-354]
touches: [Original/Fzf/Snip.Fzf.Session.UnitLibrary/Editing, Original/Fzf/Snip.Fzf.Session.UnitTests/Editing]
requirement: none
created: 2026-12-18
completed:
---
# BL-355 — Add the finder's query editor to Snip.Fzf.Session: text buffer, cursor and word motions

## Goal

`FzfQueryEditor` holds the query text and the cursor and offers every edit the query-editing actions need, with fzf's exact word and kill-ring behaviour.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). Translate the input editing of `src/terminal.go`: insert (single character and paste), `backward-char`, `forward-char`, `backward-word`, `forward-word`, `beginning-of-line`, `end-of-line`, `backward-delete-char`, `delete-char`, `delete-char/eof`, `backward-kill-word`, `kill-word`, `kill-line`, `unix-line-discard`, `unix-word-rubout`, `yank`, `transpose-chars`, `clear-query`; fzf's word boundary (a run of non-white-space for the unix forms, alphanumeric runs for the others; `--filepath-word` makes `/` a boundary, measured on the pinned fzf), the kill buffer shared by kills and `yank`, cursor positions counted in runes with display width for wide characters, and a change counter so a caller knows whether the text changed. Measure unclear cases on the pinned fzf on a pseudo-terminal (ADR-0161). The editor is a plain class; the actions that call it live in Snip.Fzf.Actions.

## Acceptance criteria

- [ ] One test per edit listed, with ASCII, wide characters, a combining mark and an empty buffer, in `Snip.Fzf.Session.UnitTests/Editing`.
- [ ] Tests pin `--filepath-word` on and off for `backward-kill-word` over `a/b/c d`, and `yank` after two kills.
- [ ] `dotnet build Snip.Fzf.Session.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Session.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Session.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Collections.Immutable`, `System.Text.Rune`, `System.Text.StringBuilder`; no I/O. The item and cursor rules are fzf's own behaviour, hand-built.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 466dc6c2 2f9f30b2 ecd494a0.
