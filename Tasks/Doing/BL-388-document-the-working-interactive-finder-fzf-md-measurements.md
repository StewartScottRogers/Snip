---
id: BL-388
title: Document the working interactive finder: Fzf.md measurements, scope and CLAUDE.md
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-385, BL-386, BL-387]
touches: [Documentation/Product/Upstreams/Fzf.md, Original/Fzf/Snip.Fzf.UnitLibrary/CLAUDE.md]
model: sonnet
requirement: none
created: 2026-12-18
completed:
---
# BL-388 — Document the working interactive finder: Fzf.md measurements, scope and CLAUDE.md

## Goal

The documentation says what is true once the finder works: Fzf.md describes the measured interactive behaviour and its known differences, and the fzf project guides no longer call the finder later work.

## Context

Part of the interactive finder plan (ADR-0161). After BL-385, BL-386 and BL-387: in `Documentation/Product/Upstreams/Fzf.md` replace the paragraph that says the interactive finder is later work and the "interactive only" cells of the Options table with what now runs, add an "Interactive measurements" section summarising the pty method and the measured frames (from the differential tests' comments), and list every `KnownDifferences.txt` entry for fzf with its reason, including `--listen`. In `Original/Fzf/Snip.Fzf.UnitLibrary/CLAUDE.md` update "Scope" and list the new part libraries (Terminal, Session, Process, Source, Render, Actions, Finder) with one line each; keep each CLAUDE.md under 8,192 characters. 

## Acceptance criteria

- [ ] Fzf.md has an "Interactive measurements" section and no sentence that says the interactive finder is not ported, and states `--listen` is refused with the exit code and message BL-383 pinned.
- [ ] `Snip.Fzf.UnitLibrary/CLAUDE.md` lists the seven part libraries and is under 8,192 characters.
- [ ] `dotnet build` is clean and `dotnet test --filter "TestCategory!=Integration"` is green.

## Notes

Docs only; no production code.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 2e1301fd 1b6b596d 44447f62.
