---
id: BL-036
title: Re-measure Snip.Ignore on the pinned ripgrep 16.0.0 and fd 10.5.2
priority: High
assignee: Claude
pipeline: direct
depends-on: [BL-003, BL-035]
touches: [Shared/Ignore/Snip.Ignore.UnitLibrary, Shared/Ignore/Snip.Ignore.UnitTests]
lane: no
requirement: none
created: 2026-12-16
completed:
---
# BL-036 — Re-measure Snip.Ignore on the pinned ripgrep 16.0.0 and fd 10.5.2

## Goal

Snip.Ignore's behaviour is confirmed against the pinned ripgrep 16.0.0 and fd 10.5.2, and corrected where it differs.

## Context

ADR-0011. BL-003 had only ripgrep 15.1.0 and no fd. The cases to repeat are the data rows of `IgnoreDirectoryTests`
and `IgnoreRulesTests`: build each as a small tree in a temporary directory, with HOME, USERPROFILE and
XDG_CONFIG_HOME pointing at an empty one, and list it with `rg --files --sort path` and with `fd`.

`GitGlobalExcludesFileTests` (BL-038, ADR-0013) was measured on 15.1.0 too: repeat its rows with `.gitconfig` and
`git/config` files in those directories, and measure whether fd finds the same file.

## Acceptance criteria

- [ ] The versions measured, 16.0.0 and 10.5.2, are recorded under Notes.
- [ ] Each case was run on both binaries, and each difference from the tests is listed under Notes.
- [ ] Each difference is fixed in Snip.Ignore with a unit test, and its `CLAUDE.md` no longer calls the behaviour provisional.
- [ ] Measure-CodeQuality.ps1 passes for Snip.Ignore.UnitLibrary.

## Notes

- Interactive only: the pinned binaries must be installed first. Remove `lane: no` once `Set-DifferentialEnvironment.ps1` reports ripgrep 16.0.0 and fd 10.5.2 as found.
- From BL-035: `GitignoreGlob.Parse` takes a `GlobRules`. Its default suits fd 10.5.2, where `a[/]b` in an ignore file matches `a/b`; rg 16.0.0 needs `GlobRules.Ripgrep16`, where it does not and a 101st nested `{` is an error. Snip.Ignore serves both, so its caller has to choose.

## Log

- 2026-12-16: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 2584f71f 1e786f5d 477f7ed5 31a77110.
