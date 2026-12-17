---
id: BL-117
title: Port bat's Git change markers and --diff into Snip.Bat.Decorations
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-116]
touches: [Original/Bat/Snip.Bat.Decorations.UnitLibrary/Changes, Original/Bat/Snip.Bat.Decorations.UnitTests/Changes]
requirement: none
created: 2026-12-17
completed:
---
# BL-117 — Port bat's Git change markers and --diff into Snip.Bat.Decorations

## Goal

Snip.Bat.Decorations shows bat 0.27.0's Git change markers (the changes style component) and --diff with --diff-context, reading the repository by hand.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 may be read and translated, but its bundled syntaxes and themes only after each one's licence is recorded (ADR-0044). The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). Translate src/diff.rs. bat compares the working file with its blob in the index (git2/libgit2). Read the repository's index and loose and packed objects with System.IO.Compression.ZLibStream behind a seam, and diff by hand as libgit2 does (Myers, no context) - no git process, no package. Measure the marker glyphs (+, ~, _, -) and colours against bat 0.27.0 in a temporary repository. Code in the Changes subfolder, tests in Changes.

## Acceptance criteria

- [ ] Added, modified and removed lines in a file tracked by a temporary Git repository get bat 0.27.0's markers, pinned by unit tests on measured output.
- [ ] --diff prints only changed lines with --diff-context N lines around them, and a file outside a repository prints as bat does, pinned by unit tests.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Decorations.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: ad954df7 dcbaa0d7 e33dada7.
