---
id: BL-721
title: Pass over a global excludes file that is a pipe or device in snip search and snip list, and find the home folder without HOME
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Shared/Ignore/Snip.Ignore.UnitLibrary, Shared/Ignore/Snip.Ignore.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/RipgrepEnvironment.cs, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/Selecting, Original/Ripgrep/Snip.Ripgrep.UnitTests/IgnoreFilesTests.cs, Original/Ripgrep/Snip.Ripgrep.UnitTests/RipgrepFixture.cs, Original/Fd/Snip.Fd.UnitLibrary/FdGlobalIgnoreFiles.cs, Original/Fd/Snip.Fd.UnitTests/FdGlobalIgnoreFilesTests.cs, Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaGitUserFiles.cs, Original/Eza/Snip.Eza.UnitTests/EzaGitTests.cs, Original/Eza/Snip.Eza.Code.UnitLibrary/Walking/GitIgnoredPaths.cs, Original/Eza/Snip.Eza.Code.UnitTests/Walking/GitIgnoredPathsTests.cs, CommandLine/Composition/Snip.Composition.UnitTests/SideEffectAudit/SideEffectCatalogue.cs, Documentation/Planning/Decisions/ADR-0383-an-ignore-file-that-was-found-is-read-only-when-it-is-a-regular-file.md, Documentation/Product/Upstreams/Fd.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-721 — Pass over a global excludes file that is a pipe or device in snip search and snip list, and find the home folder without HOME

## Goal

`snip search` and `snip list` pass over a global excludes file that is a device instead of running out of memory, `snip search` one that is a named pipe instead of waiting for ever, and `snip search` finds the home folder when `HOME` is not set.

## Context

ADR-0013. `DiskIgnoreFileSystem.ReadFile` opens whatever `File.Exists` finds, and on Unix that is true for named pipes and devices, on Windows for
named pipes. Measured on Linux on 2026-12-23 (BL-452), in a repository whose `core.excludesFile` is `~/ex`:

| `~/ex` is | rg 16.0.0 | `snip search --files` | eza 0.23.5 `--git-ignore` | `snip list --git-ignore` |
|---|---|---|---|---|
| a file | applies it | same | applies it | same |
| a named pipe | passes over it | waits for ever | waits for ever | same |
| a link to `/dev/zero` | passes over it | out of memory, aborts | passes over it | out of memory, aborts |

With `HOME` not set, rg reads `~/.config/git/ignore` of the account's own home folder; `snip search` reads none. `snip find` does all of this
right: `Original/Fd/Snip.Fd.UnitLibrary/RegularFileCheck.cs` and `FdGlobalIgnoreFiles.cs` hold the checks, and this task may move them to
`Shared/Ignore`. A named pipe in the place of a `.gitignore` or of git's configuration file makes fd wait too, so decide separately
whether the MCP server should pass over those. `snip disk` reads no global excludes file, as gdu does not.

## Acceptance criteria

- [x] With `core.excludesFile` naming a named pipe or a device, `snip search --files` in a repository lists every file and exits 0, as rg 16.0.0 does, in a unit test on Unix.
- [x] With it naming a device, `snip list --git-ignore` lists every file as eza does, in a unit test on Unix; what it does with a named pipe is decided and recorded.
- [x] With `HOME` not set or empty, `snip search` finds the account's home folder as rg does, in a unit test that reads nothing of the user who runs it.
- [x] Measure-CodeQuality.ps1 passes for every library changed.

## Notes

- ADR-0383 holds the measurements and the decisions. A file that was found is read only when it is a regular one, in every place and for every port;
  one that the caller named (`--ignore-file`, `GIT_CONFIG_GLOBAL`, `GIT_CONFIG_SYSTEM`) is read whatever it is, as rg does.
- `touches` widened: Ripgrep's environment, wrapper and `--debug` reading had to follow the new `ReadNamedFile`; `snip find` read `/.gitconfig` for a user
  without an account; `snip list --code` read a repository's configuration by itself; the side effect audit did not know `getpwuid_r`.
- Plain `snip list --git-ignore` passed over a pipe and a device already; `snip list --code` did not.
- Filed: BL-907 (a pipe that `--ignore-file` names is read twice), BL-908 (git's configuration files in `snip list`), BL-909 (error texts on Linux).

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 64dad972 344db91e ae93a406 58ece5a5.
- 2026-12-24: Doing -> Done. search, find and list pass over a pipe or device in the place of an ignore file or git's configuration, and search finds the home folder without HOME.
