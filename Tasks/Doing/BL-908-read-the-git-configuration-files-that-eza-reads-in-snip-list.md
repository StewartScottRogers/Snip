---
id: BL-908
title: Read the git configuration files that eza reads in snip list
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaGitUserFiles.cs, Original/Eza/Snip.Eza.UnitTests/Listing/EzaGitUserFilesTests.cs, Original/Eza/Snip.Eza.Code.UnitLibrary/Walking/GitIgnoredPaths.cs, Original/Eza/Snip.Eza.Code.UnitTests/Walking/GitIgnoredPathsTests.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-908 — Read the git configuration files that eza reads in snip list

## Goal

`snip list` finds git's configuration and global excludes file in the places where eza 0.23.5 does, on Linux and on Windows.

## Context

Measured on Linux (BL-721), `eza -1 --git-ignore .` in a repository, with a global excludes file that names a file:

| The excludes file is named in | eza | `snip list` |
|---|---|---|
| the file `GIT_CONFIG_GLOBAL` names | applied | not applied |
| the file `GIT_CONFIG_SYSTEM` names | applied | not applied |
| `.gitconfig` in `USERPROFILE`, `HOME` not set | not applied | applied |

`EzaGitUserFiles` says that `GIT_CONFIG_GLOBAL` is not read; that was perhaps measured on Windows only, so measure both. With `--git`, eza
still shows its column when git's configuration is a directory, `/dev/null` or a file it may not read; `snip list` leaves the column out. eza is EUPL-1.2: observe it only.

## Acceptance criteria

- [ ] The places are measured on Linux and Windows, for `--git-ignore`, `--git` and `--code`, and `Documentation/Product/Upstreams/Eza.md` lists them.
- [ ] `snip list` reads the same ones, in unit tests for each platform's answer.
- [ ] `snip list --git` shows the column where eza does when a configuration file is a directory, `/dev/null` or unreadable.
- [ ] Measure-CodeQuality.ps1 passes for every library changed.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: f9f3b9a7 624b8061 ea7a8f1a 58ece5a5.
