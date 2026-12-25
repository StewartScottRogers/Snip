---
id: BL-958
title: Keep the ignore rules of Z: and Z:\ apart in snip search
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary/Selecting/WalkedIgnoreRules.cs, Original/Ripgrep/Snip.Ripgrep.UnitTests, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests/RipgrepBehaviourDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed:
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

- [ ] A unit test on Windows shows that a bare drive and its root get different ignore rules, in either order and with several threads.
- [ ] A differential test, or a measurement with the pinned rg written under Notes, shows the same files for both orders with `-j1` and `-j4`.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for Snip.Ripgrep.UnitLibrary.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: fc584b2f f15cf202 48a3cda2.
