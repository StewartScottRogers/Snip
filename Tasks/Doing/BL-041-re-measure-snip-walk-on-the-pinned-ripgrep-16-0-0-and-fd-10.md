---
id: BL-041
title: Re-measure Snip.Walk on the pinned ripgrep 16.0.0 and fd 10.5.2
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-039, BL-019]
touches: [Shared/Walk/Snip.Walk.UnitLibrary/WalkSteps.cs, Shared/Walk/Snip.Walk.UnitLibrary/CLAUDE.md, Shared/Walk/Snip.Walk.UnitTests/DirectoryWalkerTests.cs]
lane: no
requirement: none
created: 2026-12-16
completed:
---
# BL-041 — Re-measure Snip.Walk on the pinned ripgrep 16.0.0 and fd 10.5.2

## Goal

Snip.Walk's behaviour is confirmed against the pinned ripgrep 16.0.0 and fd 10.5.2, and corrected where it differs.

## Context

ADR-0014 lists what BL-004 measured, on ripgrep 15.1.0 for Windows only, and what it chose without measuring. The
cases to repeat are those of `DirectoryWalkerTests`: build each tree in a temporary directory and list it with
`rg --files`, with and without `--sort path`, and with `fd`.

## Acceptance criteria

- [ ] The versions measured, 16.0.0 and 10.5.2, are recorded under Notes.
- [ ] Links followed and not, loops, broken links, a broken link as a root, unlistable directories at and above the depth limit, and minimum depth were run on both binaries, and each difference from the tests is listed under Notes.
- [ ] Each difference is fixed in Snip.Walk with a unit test, and its `CLAUDE.md` no longer calls the behaviour provisional.
- [ ] Measure-CodeQuality.ps1 passes for Snip.Walk.UnitLibrary.

## Notes

- Interactive only: the pinned binaries must be installed first. Remove `lane: no` once `Set-DifferentialEnvironment.ps1` reports ripgrep 16.0.0 and fd 10.5.2 as found.

## Log

- 2026-12-16: Created while finishing BL-004.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 2584f71f b003bfb5 dac90305 cbc1de9f.
