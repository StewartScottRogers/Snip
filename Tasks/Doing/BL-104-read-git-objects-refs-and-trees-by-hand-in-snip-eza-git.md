---
id: BL-104
title: Read git objects, refs and trees by hand in Snip.Eza.Git
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza/Snip.Eza.Git.UnitLibrary/Objects, Original/Eza/Snip.Eza.Git.UnitTests/Objects]
requirement: none
created: 2026-12-17
completed:
---
# BL-104 — Read git objects, refs and trees by hand in Snip.Eza.Git

## Goal

Snip.Eza.Git reads a repository's HEAD, refs and object database by hand, so the status code can list the HEAD commit's tree as path, mode and blob id.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation. The binary decides the right answer (ADR-0002); measure before pinning output. BCL only: no git library and no git child process. Tests build repositories in a temporary directory by writing .git files directly, so they stay unit tests (System.IO.Compression.ZLibStream writes and reads zlib). Split from BL-093.

Put the code in Objects/ (namespace Snip.Eza.Git.Objects) and its tests in the test project's Objects/. Needed: find the repository from a directory (walk up to a .git folder; a .git file holding "gitdir: <path>" as worktrees and submodules use), read .git/HEAD (symbolic "ref: refs/heads/<name>", or a detached commit id), resolve a ref from refs/ then packed-refs, tell an unborn branch (ref missing) from a born one, read loose objects (zlib, "<type> <size>\0" header) and packed objects (pack .idx version 2, pack entries of every type including OFS_DELTA and REF_DELTA, resolving delta chains), parse a commit's tree id and a tree's entries (mode, name, 20-byte id), and flatten a tree into path -> (mode, blob id) recursively. SHA-1 via System.Security.Cryptography.SHA1 for hashing a working file as a blob ("blob <size>\0" + bytes), which BL-102 needs.

## Acceptance criteria

- [ ] Given a .git folder, HEAD resolves to its branch name (or detached commit id, or unborn branch), through loose refs and packed-refs.
- [ ] Loose and packed objects (including OFS_DELTA and REF_DELTA chains) are read, and a commit's tree flattens to path, mode and blob id; a file's blob id hashes as git's does.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Git.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: debe7805 3c98ad58 96d7f967.
