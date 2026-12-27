---
id: BL-908
title: Read the git configuration files that eza reads in snip list
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza/Snip.Eza.Git.UnitLibrary, Original/Eza/Snip.Eza.Git.UnitTests, Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaGitRepositories.cs, Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaGitUserFiles.cs, Original/Eza/Snip.Eza.UnitTests, Original/Eza/Snip.Eza.Code.UnitLibrary/Walking/GitIgnoredPaths.cs, Original/Eza/Snip.Eza.Code.UnitTests, Shared/Ignore, Conformance/Eza/Snip.Conformance.Eza.IntegrationTests/EzaDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Product/Upstreams/Eza.md, Documentation/Planning/Decisions/ADR-0466-snip-list-finds-git-s-files-where-eza-does.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-24
completed: 2026-12-26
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

- [x] The places are measured on Linux and Windows, for `--git-ignore`, `--git` and `--code`, and `Documentation/Product/Upstreams/Eza.md` lists them.
- [x] `snip list` reads the same ones, in unit tests for each platform's answer.
- [x] `snip list --git` shows the column where eza does when a configuration file is a directory, `/dev/null` or unreadable.
- [x] Measure-CodeQuality.ps1 passes for every library changed.

## Notes

- The search for the files moved to `GitUserFileSearch` in `Snip.Eza.Git`, so `--git` and `--code` share it; `EzaGitUserFiles` is gone. ADR-0466.
- `touches` widened: the configuration reader and the search are in `Snip.Eza.Git`; `GitGlobalExcludesFile.Locate` lost the argument only eza passed (`Shared/Ignore`); no other task in Doing names these.
- Fixed on the spot, same code, measured: the excludes setting is read as git reads it (quotes, comments, `include`, `~/` in includes); `--code` ignores nothing when git cannot open the repository; an unreadable excludes file no longer drops the column.
- The criterion about the column also holds for the repository's own configuration.
- Left, in `KnownDifferences.txt`: a named pipe (eza waits), a `.gitconfig` linked to itself, Git on Windows not on `PATH`. `includeIf` stays BL-937.

## Log

- 2026-12-24: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: f9f3b9a7 624b8061 ea7a8f1a 58ece5a5.
- 2026-12-26: Doing -> Done. snip list finds git's configuration and excludes file where eza does on Linux and Windows, for --git, --git-ignore and --code
