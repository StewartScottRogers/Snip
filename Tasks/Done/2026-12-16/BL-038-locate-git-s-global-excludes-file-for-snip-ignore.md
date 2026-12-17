---
id: BL-038
title: Locate git's global excludes file for Snip.Ignore
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-003]
touches: [Shared/Ignore/Snip.Ignore.UnitLibrary/GitGlobalExcludesFile.cs, Shared/Ignore/Snip.Ignore.UnitTests/GitGlobalExcludesFileTests.cs, Shared/Ignore/Snip.Ignore.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-16
completed: 2026-12-16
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

- [x] The lookup order and path expansion were measured and are covered by unit tests.
- [x] The locator reads no ambient state.
- [x] Measure-CodeQuality.ps1 passes for Snip.Ignore.UnitLibrary.

## Notes

- Measured on ripgrep 15.1.0 on Windows, the version BL-003 used: the pinned 16.0.0 is not installed
  (`Set-DifferentialEnvironment.ps1` reports `wrong`). BL-036 repeats the cases on 16.0.0 and now names these tests.
- The order, the line that counts as the setting and the expansion are in ADR-0013. Surprises: section headers are
  ignored, the first setting wins, a path with a space or a trailing comment is passed over, every `~` is expanded,
  and on Windows the home directory is `USERPROFILE`, not `HOME`.
- Not measured, Snip's own choice: with no home directory `~` stays as written, and with no XDG_CONFIG_HOME either
  the answer is null.
- The tests use an in-memory file system and compare full paths, so they do not depend on the platform.
- `touches` gained the library's `CLAUDE.md`, whose text said the caller locates the file.
- Measure-CodeQuality.ps1: 100% line, 100% branch, 0 of 57 members failing.

## Log

- 2026-12-16: Created.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 6c3ac030 9bed9aa6 31a77110.
- 2026-12-16: Doing -> Done. Snip.Ignore finds git's global excludes file where ripgrep 15.1.0 does
