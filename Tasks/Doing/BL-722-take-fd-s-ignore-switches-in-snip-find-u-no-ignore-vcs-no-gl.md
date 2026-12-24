---
id: BL-722
title: Take fd's ignore switches in snip find: -u, --no-ignore-vcs, --no-global-ignore-file, --no-require-git and --no-ignore-parent
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-452]
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary, Original/Fd/Snip.Fd.Options.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdWalkOptions.cs, Original/Fd/Snip.Fd.UnitLibrary/FdAiHelp.cs, Original/Fd/Snip.Fd.UnitTests/FdGlobalIgnoreFilesTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-722 — Take fd's ignore switches in snip find: -u, --no-ignore-vcs, --no-global-ignore-file, --no-require-git and --no-ignore-parent

## Goal

`snip find` takes fd 10.5.2's switches for ignore files, which it refuses today as not yet ported.

## Context

The switches are `-u`/`--unrestricted`, `--no-ignore-vcs`, `--no-global-ignore-file`, `--no-require-git`, `--no-ignore-parent`, and the hidden ones that
undo them: `--ignore`, `--ignore-vcs`, `--require-git`, `--ignore-parent` and `--no-hidden`. `Snip.Ignore` has an option for each effect. What fd does is
in `src/cli.rs`, `main.rs` and `walk.rs` at v10.5.2, and in `Documentation/Product/Upstreams/Fd.md`, "The user's own ignore files". Measured on
2026-12-23 (BL-452): `--no-ignore-vcs` turns off git's global excludes file but not `fd/ignore`, `--no-global-ignore-file` only `fd/ignore`, `-u` is
`-H -I`, and `--no-require-git` applies git's files outside a repository.

## Acceptance criteria

- [ ] Each switch gives fd 10.5.2's results in `FdDifferentialTests`, with git's global excludes file and `fd/ignore` present and absent.
- [ ] Each switch and the one that undoes it, in both orders, is covered by unit tests with results measured on fd 10.5.2.
- [ ] `snip --ai-help find` and Fd.md describe the switches.
- [ ] Measure-CodeQuality.ps1 passes for Snip.Fd.Options.UnitLibrary and Snip.Fd.UnitLibrary.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: bcaa17e9 af778b9c c41a78d9 b2475260.
