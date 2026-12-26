---
id: BL-907
title: Read a pipe that --ignore-file names once in snip search
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary/Selecting/WalkedIgnoreRules.cs, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/Selecting/ReadIgnoreFiles.cs, Original/Ripgrep/Snip.Ripgrep.UnitTests/IgnoreFilesTests.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-907 — Read a pipe that --ignore-file names once in snip search

## Goal

`snip search --ignore-file <(...)` applies the rules that the pipe gives, as rg does.

## Context

`WalkedIgnoreRules` reads each explicit ignore file twice or more: once by itself, to report what is wrong with it, and again for every search root.
The second reading of a pipe finds nothing. Measured on Linux (BL-721), in a directory with `a.txt` and `b.txt`:

| Command line | rg 16.0.0 | `snip search` |
|---|---|---|
| `--files --ignore-file <(echo a.txt)` | `b.txt` | both files |
| `--files --ignore-file /dev/stdin .`, `a.txt` piped in | `b.txt` | both files |

The second reading of a named pipe whose one writer has gone waits for ever. ADR-0383 says why such a file is read at all.
`--debug` counts the readings (`explicitReadCount`).

## Acceptance criteria

- [ ] In a unit test, `snip search --files --ignore-file p`, with `p` a pipe that is written once, applies its rules, with one and with two search roots, and with `--debug`.
- [ ] Both command lines above give rg 16.0.0's output on Linux.
- [ ] Measure-CodeQuality.ps1 passes for every library changed.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: e4c51649 79e4849a 58ece5a5.
