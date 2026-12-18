---
id: BL-410
title: Describe the new fzf Terminal and Session folders in their CLAUDE.md files
priority: Normal
assignee: Claude
pipeline: docs
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Session.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-410 — Describe the new fzf Terminal and Session folders in their CLAUDE.md files

## Goal

`Snip.Fzf.Terminal` and `Snip.Fzf.Session`'s CLAUDE.md files describe every folder now in them, each under 8,192 characters.

## Context

Four tasks added folders their CLAUDE.md doesn't mention, because the file was outside their touches: BL-350 (Terminal `Screen/`, AnsiScreen and SgrParser), BL-351 (Terminal `Output/`, the frame writer), BL-349 (Terminal `Input/`, the decoder and its decisions: split UTF-8 joined within the escape delay, paste arrives whole, cursor reports become events, Alt-Enter and ctrl-h spellings) and BL-355 (Session `Editing/`, FzfQueryEditor; `transpose-chars` is not an fzf 0.76.0 action). Read each task's Log for the decisions to record.

## Acceptance criteria

- [x] `Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/CLAUDE.md` has a section for each of `Model/`, `Screen/`, `Output/` and `Input/`, stating each folder's contract and the decisions its task Log records.
- [x] `Original/Fzf/Snip.Fzf.Session.UnitLibrary/CLAUDE.md` has a section for `Editing/`.
- [x] Both files are at most 8,192 characters.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 4d2f4879 451334a5 b13d9db9.
- 2026-12-18: Doing -> Done. Terminal CLAUDE.md describes Model, Screen, Output and Input; Session CLAUDE.md describes Editing; both under 8,192 characters
