---
id: BL-721
title: Pass over a global excludes file that is a pipe or device in snip search and snip list, and find the home folder without HOME
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Shared/Ignore/Snip.Ignore.UnitLibrary, Shared/Ignore/Snip.Ignore.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/Selecting/IgnoreSettings.cs, Original/Ripgrep/Snip.Ripgrep.UnitTests/IgnoreFilesTests.cs]
requirement: none
created: 2026-12-23
completed:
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

- [ ] With `core.excludesFile` naming a named pipe or a device, `snip search --files` in a repository lists every file and exits 0, as rg 16.0.0 does, in a unit test on Unix.
- [ ] With it naming a device, `snip list --git-ignore` lists every file as eza does, in a unit test on Unix; what it does with a named pipe is decided and recorded.
- [ ] With `HOME` not set or empty, `snip search` finds the account's home folder as rg does, in a unit test that reads nothing of the user who runs it.
- [ ] Measure-CodeQuality.ps1 passes for every library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 64dad972 344db91e ae93a406 58ece5a5.
