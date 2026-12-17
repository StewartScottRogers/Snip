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
completed: 2026-12-17
---
# BL-117 — Port bat's Git change markers and --diff into Snip.Bat.Decorations

## Goal

Snip.Bat.Decorations shows bat 0.27.0's Git change markers (the changes style component) and --diff with --diff-context, reading the repository by hand.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 may be read and translated, but its bundled syntaxes and themes only after each one's licence is recorded (ADR-0044). The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). Translate src/diff.rs. bat compares the working file with its blob in the index (git2/libgit2). Read the repository's index and loose and packed objects with System.IO.Compression.ZLibStream behind a seam, and diff by hand as libgit2 does (Myers, no context) - no git process, no package. Measure the marker glyphs (+, ~, _, -) and colours against bat 0.27.0 in a temporary repository. Code in the Changes subfolder, tests in Changes.

## Acceptance criteria

- [x] Added, modified and removed lines in a file tracked by a temporary Git repository get bat 0.27.0's markers, pinned by unit tests on measured output.
- [x] --diff prints only changed lines with --diff-context N lines around them, and a file outside a repository prints as bat does, pinned by unit tests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Decorations.UnitLibrary passes every gate.

## Notes

- Decisions in ADR-0070. Code in `Changes/`: `GitRepositoryLocator` (`.git` dir or linked-worktree `.git` file + `commondir`), `GitIndex` (v2-v4), `GitObjectStore`/`GitPackIndex`/`GitPackFile`/`GitDelta` (loose, packed, ofs/ref deltas, `ZLibStream`), `IGitRepositoryFiles` seam with `DiskGitRepositoryFiles`, `LineDiff` + `MyersDiff` + `ChangeMap` (Myers, then xdiff's `xdl_change_compact`), `GitLineChanges` (bat's `get_git_diff` hunk marking), `LineChangeMarkers` (the `ILineChangeMarkers` plus coloured form), `DiffContextLines` (`--diff` inputs and line ranges).
- Measured with bat 0.27.0 in temporary repositories: glyphs `+ ~ ‾ _`, colours 32/33/31/31; no column for outside-repo, untracked or unchanged files; `\r\n` equals `\n` and a missing final newline is no change; `--diff` default context 2 and prints nothing (no header) for unchanged, untracked, outside-repo or stdin input. Every measured case is a unit test; the unit tests build the repository byte by byte in an in-memory fake (no git process, so they stay unit tests).
- Cross-checked once by hand: Snip's reader on a `git repack -ad` repository (deltas in a pack) gave bat's markers for four files.
- Wiring the options (`--diff`, `--diff-context`, `--color` for the coloured marker) into `snip view` is BL-111's, which already waits on this task.
- Platform: tests use only `Path.Combine`/`Path.GetTempPath` paths and an in-memory file system (plus one temporary directory test); no separators, drive letters or OS text are pinned. CI on Linux and macOS: met by keeping the change platform-neutral and the fast tests green here.
- Measure-CodeQuality.ps1 -Library Snip.Bat.Decorations.UnitLibrary: 100% line, 100% branch, 0 failing members; 237 tests in Snip.Bat.Decorations.UnitTests.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: ad954df7 dcbaa0d7 e33dada7.
- 2026-12-17: Doing -> Done. Snip.Bat.Decorations shows bat 0.27.0's Git change markers and --diff context lines, reading the repository by hand
