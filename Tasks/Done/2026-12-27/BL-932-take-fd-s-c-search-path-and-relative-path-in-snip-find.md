---
id: BL-932
title: Take fd's -C, --search-path and --relative-path in snip find
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptionCatalogue.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptions.cs, Original/Fd/Snip.Fd.Options.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdAiHelp.cs, Conformance/Fd, Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Fd/Snip.Fd.UnitLibrary/FdSearchRoots.cs, Original/Fd/Snip.Fd.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdBaseDirectory.cs, Original/Fd/Snip.Fd.UnitLibrary/FdCommand.cs, Original/Fd/Snip.Fd.UnitLibrary/FdPathFiles.cs, Original/Fd/Snip.Fd.UnitLibrary/CLAUDE.md, Original/Fd/Snip.Fd.Exec.UnitLibrary/FdProcessStart.cs, Original/Fd/Snip.Fd.Exec.UnitLibrary/ProcessCommandLauncher.cs, Original/Fd/Snip.Fd.Exec.UnitTests, Shared/Walk/Snip.Walk.UnitLibrary/WalkSteps.cs, Shared/Walk/Snip.Walk.UnitTests, Documentation/Product/Upstreams/Fd.md]
requirement: none
created: 2026-12-24
completed: 2026-12-27
---
# BL-932 — Take fd's -C, --search-path and --relative-path in snip find

## Goal

`snip find` takes `-C`/`--base-directory`, `--search-path` and the hidden `--relative-path` as fd 10.5.2 does.

## Context

Found in BL-903. `FdOptionCatalogue` names the options, but `snip find` refuses them as not yet ported. `--relative-path` undoes `--absolute-path`. Measure the usage lines `--search-path` changes, a base directory that is missing, and the directory `-x` commands start in.

Noted in BL-954: a drive-relative search path such as `Z:` or `Z:sub` must start from the base directory, not from the folder the process runs
in. `IgnoreDirectory.OpenRoot` (`Shared/Ignore/Snip.Ignore.UnitLibrary`) resolves one with `Path.GetFullPath` of one argument, so with
`--base-directory` the ignore files would be read from the wrong folder, and `FdSearchRoots.Resolve` looks for the folder with
`Path.Combine(workingDirectory, path)`, which has the same fault. `ListedPath.FromWorkingDirectory` does it right. `OpenRoot` is shared with
`snip search`: add it to `touches` first. Measured with fd 10.5.2: `. Z: --base-directory ign` lists `Z:keep\...`,
`. Z:deep --base-directory sub` finds the folder below `sub`, and `-a` gives full paths below the base directory.

## Acceptance criteria

- [x] Differential tests in Snip.Conformance.Fd.IntegrationTests compare each option, its aliases, its combinations and each usage error with fd 10.5.2.
- [x] Fd.md and `snip --ai-help find` describe the options, and the "Not yet ported" list no longer names them.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

- touches widened (no task in Doing names them): the base directory reaches the command, the exec library (child working directory), and Walk (a drive-relative root read its ignore files from the process's drive folder, BL-954).
- Decided in ADR-0502. Measured on Windows and Linux; macOS not.
- Also fixed: FdResultLimitTests deleted a dangling link with Directory.Delete, which fails on Linux (from BL-931).

## Log

- 2026-12-24: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 79a2011f 8bf5493a 8374a2f7.
- 2026-12-27: Doing -> Done. snip find takes -C/--base-directory, --search-path and --relative-path as fd 10.5.2 does
