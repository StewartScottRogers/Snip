---
id: BL-452
title: Read git's global excludes file in snip find as fd 10.5.2 does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-036]
touches: [Original/Fd/Snip.Fd.UnitLibrary, Original/Fd/Snip.Fd.UnitTests]
requirement: none
created: 2026-12-21
completed:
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

- [ ] In a repository whose configured global excludes file holds `a`, `snip find` skips `a`, and `snip find -I` lists it, in unit tests with the expected output measured on fd 10.5.2.
- [ ] fd's own global ignore file is read where fd 10.5.2 reads it, in unit tests, and the measured places are under Notes.
- [ ] The tests read no configuration of the user who runs them.
- [ ] Measure-CodeQuality.ps1 passes for Snip.Fd.UnitLibrary.

## Notes

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: ad2dc4de ce6ce942 1c0a22a8 245868ff.
