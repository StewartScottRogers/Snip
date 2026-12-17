---
id: BL-101
title: Read the git index (versions 2-4) by hand in Snip.Eza.Git
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza/Snip.Eza.Git.UnitLibrary/Index, Original/Eza/Snip.Eza.Git.UnitTests/Index]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-101 — Read the git index (versions 2-4) by hand in Snip.Eza.Git

## Goal

Snip.Eza.Git reads a repository's .git/index (versions 2, 3 and 4) by hand into its entries: path, stage, mode, blob id, size and modification time.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation. The binary decides the right answer (ADR-0002); measure before pinning output. BCL only: no git library and no git child process. Tests build repositories in a temporary directory by writing .git files directly, so they stay unit tests (System.IO.Compression.ZLibStream writes and reads zlib). Split from BL-093.

Put the code in Index/ (namespace Snip.Eza.Git.Index) and its tests in the test project's Index/. The index format: "DIRC" signature, version, entry count; each entry has ctime, mtime (seconds and nanoseconds), dev, ino, mode, uid, gid, size, 20-byte id, flags (stage in bits 12-13, name length, extended flag in version 3+ adding a 16-bit extended flags word), and the path - NUL padded to a multiple of 8 in versions 2 and 3, prefix-compressed (a varint of bytes to strip from the previous path, then a NUL-terminated suffix, no padding) in version 4. Extensions after the entries are skipped. Stage 1-3 entries mark a conflict (BL-102 shows them as "U"). A missing index is an empty index.

## Acceptance criteria

- [x] Index files of versions 2, 3 (with an extended-flags entry) and 4 (prefix-compressed paths) read to the same entries, with stage, mode, blob id, size and mtime; extensions are skipped and a missing index reads as empty.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Git.UnitLibrary passes every gate.

## Notes
- Plan: `Index/GitIndexEntry` (record: path, stage, mode, blob id, size, mtime seconds and nanoseconds) and `Index/GitIndexReader` (`Read(ReadOnlySpan<byte>)`, `ReadFromGitDirectory(gitDirectory)`). No eza output is pinned here: the index format is git's, so the oracle is real git - the v2 (with TREE extension), v3 (with an intent-to-add extended-flags entry) and v4 fixtures in `GitIndexReaderTests` are bytes `git` itself wrote, checked against `git ls-files --debug -s`. Hand-written bytes (`GitIndexBytes`) cover conflict stages 1-3, full 8-NUL padding, two-byte v4 strip varints and every cut-short case.
- Choices (sensible defaults): a malformed index (bad signature, version outside 2-4, cut short, v4 strip past the previous path) throws `InvalidDataException`, so BL-102 decides what eza shows for it; the trailing checksum is not verified and ids are read as 20-byte SHA-1 (a SHA-256 repository is not read correctly yet); an extended flag is honoured in any version.
- Verified: dotnet build clean, 37 fast test projects green, `Measure-CodeQuality.ps1 -Library Snip.Eza.Git.UnitLibrary`: 100% line, 100% branch, 0 failing members, worst CRAP 8. Tests are platform-neutral (byte arrays and a temporary directory only).

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 0c6d74a9 96d7f967.
- 2026-12-17: Doing -> Done. Snip.Eza.Git reads git index versions 2, 3 and 4 into entries by hand
