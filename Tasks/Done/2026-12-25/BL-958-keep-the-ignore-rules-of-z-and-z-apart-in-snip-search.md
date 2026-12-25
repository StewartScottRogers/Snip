---
id: BL-958
title: Keep the ignore rules of Z: and Z:\ apart in snip search
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary/Selecting, Original/Ripgrep/Snip.Ripgrep.UnitTests, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests/RipgrepBehaviourDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-25
---
# BL-958 — Keep the ignore rules of Z: and Z:\ apart in snip search

## Goal

`snip search` given both a bare drive and its root, as in `snip search x Z: Z:\`, applies to each only its own ignore rules, as rg does.

## Context

Found in BL-954 and measured in BL-929 on Windows with the pinned rg: files are listed that are ignored and left out that are not, with
the default several threads. `Z:` is the drive's current folder and `Z:\` its root, but `WalkedIgnoreRules.KeyOf` trims the separator at the end, so
both have one key in `directories` and the second root gets the first one's rules.

Measured from `Q:\cur` with `--files`, where `Q:\.ignore` holds `/a.txt` and `Q:\cur\.ignore` holds `/b.txt`:

- `Q: Q:\ -j4`: rg lists `Q:a.txt`, `Q:c.txt` and `Q:\b.txt`; snip lists `Q:b.txt`, which is ignored, and leaves out `Q:a.txt`.
- `Q:\ Q: -j4`: snip lists `Q:\a.txt` and `Q:\cur\b.txt`, both ignored, and leaves out `Q:\b.txt`.
- Either root alone, and both with `-j1`: the same as rg.

## Acceptance criteria

- [x] A unit test on Windows shows that a bare drive and its root get different ignore rules, in either order and with several threads.
- [x] A differential test, or a measurement with the pinned rg written under Notes, shows the same files for both orders with `-j1` and `-j4`.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for Snip.Ripgrep.UnitLibrary.

## Notes

- `touches` widened to the folder `Selecting`: the depth comes from `HaystackWalk`, and `AncestorsRead` and `IgnoreFileNames` had the opposite fault. No
  other task in `Doing` touches it.
- The key is now what the paths of a directory's entries start with, unchanged, and its depth below the search path. The depth matters for `a a/b` with
  `--no-ignore-parent`: several threads could give one of them the rules of the other, on every platform.
- One folder given as `q:\a`, `\\?\Q:\a`, `\\.\Q:\a` or `Q:\a`, or as a share with and without `\\?\UNC\`, had several names in `AncestorsRead`, so a bad line of an
  ignore file above it was reported again, with a garbled name. It now has one name, as in rg.
- Measured on 2026-12-25 with rg 16.0.0, from `Q:\cur`, with 36 lists of search paths, each with `-j1` and `-j4`, and alone, with `--no-ignore-parent`, `--max-depth 1` and
  `-g`: `Q:` and `Q:\` in both orders, `Q:sub`, `.`, `./`, `sub//`, `/`, `//`, `\cur`, `..`, `Q:/`, `\\?\` and `\\.\` forms, `q:`. All list what rg lists, but `Q:.` and `SUB`.
  Those two differ with one search path as well, by the rules the shared ignore layer reads: filed as a task of its own.
- fd: 64 of the same lists give fd's result. The shared walk hands each entry its own directory, so `snip find` never had this fault.
- No differential test was added: the drive's root is outside the fixture, and what it holds differs between computers. The unit test runs the whole
  command on a disk made up for it. `/` and `//` on Linux and macOS were not measured.

## Log

- 2026-12-24: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: fc584b2f f15cf202 48a3cda2.
- 2026-12-25: Doing -> Done. Rules kept by path start and depth; 477 ripgrep differential tests pass, quality 100%
