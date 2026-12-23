---
id: BL-452
title: Read git's global excludes file in snip find as fd 10.5.2 does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-036]
touches: [Original/Fd/Snip.Fd.UnitLibrary, Original/Fd/Snip.Fd.UnitTests, Conformance/Fd/Snip.Conformance.Fd.IntegrationTests, Documentation/Product/Upstreams/Fd.md, THIRD-PARTY-NOTICES.txt]
requirement: none
created: 2026-12-21
completed: 2026-12-23
---
# BL-452 — Read git's global excludes file in snip find as fd 10.5.2 does

## Goal

`snip find` skips what git's global excludes file names, as fd 10.5.2 does.

## Context

ADR-0011, ADR-0013. `FdWalkOptions.From` leaves `IgnoreOptions.GlobalGitIgnoreFile` null, so `snip find` lists entries
that fd skips. BL-036 measured that fd 10.5.2 reads the file, only inside a repository, and that
`GitGlobalExcludesFile.Locate` (default `rules`) finds the same one. It needs the working directory, the home
directory (`USERPROFILE` on Windows, `HOME` elsewhere) and the values of `XDG_CONFIG_HOME`, `GIT_CONFIG_GLOBAL` and
`GIT_CONFIG_SYSTEM`. fd also documents a global ignore file of its own (`fd/ignore` in its configuration directory);
measure where it looks on Windows and elsewhere, and pass it as `ExplicitIgnoreFiles`. `-I` turns both off.
Measure with HOME, USERPROFILE, APPDATA and XDG_CONFIG_HOME of the child process pointing at a temporary directory.

## Acceptance criteria

- [x] In a repository whose configured global excludes file holds `a`, `snip find` skips `a`, and `snip find -I` lists it, in unit tests with the expected output measured on fd 10.5.2.
- [x] fd's own global ignore file is read where fd 10.5.2 reads it, in unit tests, and the measured places are under Notes.
- [x] The tests read no configuration of the user who runs them.
- [x] Measure-CodeQuality.ps1 passes for Snip.Fd.UnitLibrary.

## Notes

- `touches` widened: the differential tests now give both programs a home of their own and cover both files; Fd.md holds what was
  measured; the notice of the `etcetera` crate, whose rule for the configuration directory fd uses, now names `snip find`.
- Measured places of fd's own file: `fd/ignore` in `APPDATA` on Windows (`~/.config` and `XDG_CONFIG_HOME` are not read there); elsewhere in
  `XDG_CONFIG_HOME` when it is a full path, else `~/.config`. An empty or unset `HOME` or `APPDATA` means the account's own folder.
- 57 cases ran on fd 10.5.2 and `snip find` on Windows, and 70 and 15 more on Linux. All agree but the switches `snip find` does not take yet (BL-701).
- A global file that is a named pipe or a device is never opened: `File.Exists` is true for them, so `RegularFileCheck` asks the system. A pipe
  as git's configuration file, or as a `.gitignore`, makes fd wait, and `snip find` too.
- `[include]` and `[includeIf]` are not read by fd, nor by `GitGlobalExcludesFile.Locate`.
- `snip search` and `snip list` differ from rg and eza on pipes, devices and an unset `HOME`: BL-700. `snip disk` has no such file, as gdu.

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: ad2dc4de ce6ce942 1c0a22a8 245868ff.
- 2026-12-23: Doing -> Done. snip find reads git's global excludes file and fd's own fd/ignore where fd 10.5.2 does, and never opens a pipe or device there.
