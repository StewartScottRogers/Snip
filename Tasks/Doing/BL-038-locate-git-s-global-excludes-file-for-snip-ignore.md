---
id: BL-038
title: Locate git's global excludes file for Snip.Ignore
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-003]
touches: [Shared/Ignore/Snip.Ignore.UnitLibrary/GitGlobalExcludesFile.cs, Shared/Ignore/Snip.Ignore.UnitTests/GitGlobalExcludesFileTests.cs]
requirement: none
created: 2026-12-16
completed:
---
# BL-038 — Locate git's global excludes file for Snip.Ignore

## Goal

Snip.Ignore finds git's global excludes file, so a port can set `IgnoreOptions.GlobalGitIgnoreFile`.

## Context

BL-003 applies the file but leaves finding it to the caller. Measured on ripgrep 15.1.0: with no git configuration,
`$XDG_CONFIG_HOME/git/ignore` is used. Still to measure: `core.excludesFile` in `~/.gitconfig` and in
`$XDG_CONFIG_HOME/git/config`, which of them wins, `~` expansion, quoting, and the default when XDG_CONFIG_HOME
is not set. Environment values and the home directory are inputs; files come through `IIgnoreFileSystem`.

## Acceptance criteria

- [ ] The lookup order and path expansion were measured and are covered by unit tests.
- [ ] The locator reads no ambient state.
- [ ] Measure-CodeQuality.ps1 passes for Snip.Ignore.UnitLibrary.

## Notes



## Log

- 2026-12-16: Created.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 6c3ac030 9bed9aa6 31a77110.
