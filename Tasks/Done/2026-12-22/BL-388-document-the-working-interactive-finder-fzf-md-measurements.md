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
completed: 2026-12-22
---
# BL-388 — Document the working interactive finder: Fzf.md measurements, scope and CLAUDE.md

## Goal

The documentation says what is true once the finder works: Fzf.md describes the measured interactive behaviour and its known differences, and the fzf project guides no longer call the finder later work.

## Context

Part of the interactive finder plan (ADR-0161). After BL-385, BL-386 and BL-387: in `Documentation/Product/Upstreams/Fzf.md` replace the paragraph that says the interactive finder is later work and the "interactive only" cells of the Options table with what now runs, add an "Interactive measurements" section summarising the pty method and the measured frames (from the differential tests' comments), and list every `KnownDifferences.txt` entry for fzf with its reason, including `--listen`. In `Original/Fzf/Snip.Fzf.UnitLibrary/CLAUDE.md` update "Scope" and list the new part libraries (Terminal, Session, Process, Source, Render, Actions, Finder) with one line each; keep each CLAUDE.md under 8,192 characters. 

## Acceptance criteria

- [x] Fzf.md has an "Interactive measurements" section and no sentence that says the interactive finder is not ported, and states `--listen` is refused with the exit code and message BL-383 pinned.
- [x] `Snip.Fzf.UnitLibrary/CLAUDE.md` lists the seven part libraries and is under 8,192 characters.
- [x] `dotnet build` is clean and `dotnet test --filter "TestCategory!=Integration"` is green.

## Notes

Docs only; no production code.

- Fzf.md was checked against the finder's code, the differential tests in `Interactive/` and `KnownDifferences.txt`. The CI result it quotes (201 of 201) is BL-387's run; no pty test was run for this task.
- `--listen`, `-f --history=nope/x` (snip filters, exit 0) and `--no-listen-unsafe` (unknown option) were run on the built `snip.exe`.
- `KnownDifferences.txt` has two `fuzzy` entries: `--listen` and the SIGPIPE one.
- The guide had no "Scope" section; one was added.
- Full fast suite (`dotnet test --no-build`): 103 test projects passed.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 2e1301fd 1b6b596d 44447f62.
- 2026-12-22: Doing -> Done. Fzf.md and the fuzzy guide describe the working interactive finder
