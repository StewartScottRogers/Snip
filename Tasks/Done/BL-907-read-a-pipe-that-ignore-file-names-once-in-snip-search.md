---
id: BL-907
title: Read a pipe that --ignore-file names once in snip search
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary/Selecting/WalkedIgnoreRules.cs, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/Selecting/ReadIgnoreFiles.cs, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/Selecting/NamedFilesReadOnce.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Original/Ripgrep/Snip.Ripgrep.UnitTests/IgnoreFilesTests.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-26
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

- [x] In a unit test, `snip search --files --ignore-file p`, with `p` a pipe that is written once, applies its rules, with one and with two search roots, and with `--debug`.
- [x] Both command lines above give rg 16.0.0's output on Linux.
- [x] Measure-CodeQuality.ps1 passes for every library changed.

## Notes

- `NamedFilesReadOnce` (new, in `Selecting/`; added to `touches`) keeps what each named ignore file gave, or how it failed, for the run.
  `WalkedIgnoreRules` reads through it. `ReadIgnoreFiles` was not changed.
- Measured on Linux against rg 16.0.0 in a container: process substitution, `/dev/stdin` with one and two roots, a search, and a named pipe
  written once with `-j1` and several threads give the same lines and exit code. A pipe that is never written makes both wait (through the MCP
  server ADR-0459 ends that). `/dev/zero`: rg did not end in 30 s; snip reports it once and lists on.
- One difference is noted in `KnownDifferences.txt`: the same pipe given twice under one name.

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: e4c51649 79e4849a 58ece5a5.
- 2026-12-26: Doing -> Done. snip search reads each --ignore-file once, so a pipe's rules apply to every search root as in rg
