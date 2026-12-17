---
id: BL-103
title: Compute eza's --git-repos and --git-repos-no-status columns in Snip.Eza.Git
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-104, BL-101, BL-102]
touches: [Original/Eza/Snip.Eza.Git.UnitLibrary/Repos, Original/Eza/Snip.Eza.Git.UnitTests/Repos]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-103 — Compute eza's --git-repos and --git-repos-no-status columns in Snip.Eza.Git

## Goal

Snip.Eza.Git gives each directory eza 0.23.5's --git-repos column (repository state and branch) and --git-repos-no-status column (branch only).

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation. The binary decides the right answer (ADR-0002); measure before pinning output. BCL only: no git library and no git child process. Tests build repositories in a temporary directory by writing .git files directly, so they stay unit tests (System.IO.Compression.ZLibStream writes and reads zlib). Split from BL-093.

Builds on BL-104 (HEAD, branch) and BL-102 (whether a repository has any change). Put the code in Repos/ and its tests in the test project's Repos/. Last part of BL-093's split: when this is Done, BL-093's work is complete.

Measured on 2026-12-17 with the pinned eza 0.23.5 (eza.exe, Windows x64, `[+git]`) for BL-093, `-l --git --no-time --no-user --no-filesize --no-permissions`, from Git Bash with MSYS_NO_PATHCONV=1, fixture repositories built with git in a temporary directory, `-l --git-repos`:
- A directory that is the root of a repository: state, space, branch padded to the widest branch in the listing, space, name. Clean "|" (ESC[32m with --color=always); changed (untracked, modified or staged) "+"; a repository with only ignored untracked files is clean "|". Branch name in ESC[32m; a detached HEAD shows "HEAD" in ESC[33m; an unborn branch (no commits) shows "-".
- A directory or file that is not a repository root (including files inside a repository): "- -" (state "-", branch "-").
- --git-repos-no-status: the branch column only, same padding ("topic r", "-     r2").
- --git with --git-repos outside a repository showed only the repos columns.
Measure the colours of "+", "-" and the unborn "-" before pinning them.

## Acceptance criteria

- [x] --git-repos and --git-repos-no-status give the branch name and repository state as eza 0.23.5 does (measured), for clean, changed, detached, unborn and non-repository directories.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Git.UnitLibrary passes every gate.

## Notes

- Delivered in Snip.Eza.Git.UnitLibrary/Repos: GitRepositorySummaryReader.Read(directory, globalExcludesFile) returns GitRepositorySummary (GitRepositoryState NotRepository/Clean/Changed, GitRepositoryBranchKind None/MainOrMaster/Other/Detached, branch name, StateText, BranchText). Decisions in ADR-0065.
- Measured on 2026-12-17 with the pinned eza 0.23.5 beyond the Context: main and master are green (ESC[32m) but every other branch is yellow (ESC[33m, like HEAD); "+" is ESC[1;33m; "-" (state and branch, unborn included) is ESC[1;90m. A bare repository, an empty .git folder and a junk .git file are "- -"; a .git folder itself is its repository top ("| main .git"); a gitdir: file makes a repository using that git directory. Colours and padding are left to Snip.Eza.Render.
- Defaults taken: a git directory must hold HEAD and its common directory objects and refs (git's own test); a corrupt repository raises rather than printing "- -" (not measured).
- Platform: tests write repositories only in a temporary directory, with forward-slash gitdir text; no platform-specific output. dotnet build clean, fast tests green (49 projects; Snip.Eza.Git.UnitTests 142); Measure-CodeQuality.ps1 -Library Snip.Eza.Git.UnitLibrary: 0 failing members. CI on Linux and macOS is met by keeping the change platform-neutral.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: f1ae5eba 96d7f967.
- 2026-12-17: Doing -> Done. Snip.Eza.Git gives each directory eza 0.23.5's measured --git-repos state and branch
