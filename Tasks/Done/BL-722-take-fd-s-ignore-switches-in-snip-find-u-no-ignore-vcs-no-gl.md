---
id: BL-722
title: Take fd's ignore switches in snip find: -u, --no-ignore-vcs, --no-global-ignore-file, --no-require-git and --no-ignore-parent
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-452]
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary, Original/Fd/Snip.Fd.Options.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdWalkOptions.cs, Original/Fd/Snip.Fd.UnitLibrary/FdAiHelp.cs, Original/Fd/Snip.Fd.UnitTests/FdIgnoreSwitchesTests.cs, Conformance/Fd/Snip.Conformance.Fd.IntegrationTests/FdIgnoreSwitchDifferentialTests.cs, Documentation/Product/Upstreams/Fd.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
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

- [x] Each switch gives fd 10.5.2's results in `FdDifferentialTests`, with git's global excludes file and `fd/ignore` present and absent.
- [x] Each switch and the one that undoes it, in both orders, is covered by unit tests with results measured on fd 10.5.2.
- [x] `snip --ai-help find` and Fd.md describe the switches.
- [x] Measure-CodeQuality.ps1 passes for Snip.Fd.Options.UnitLibrary and Snip.Fd.UnitLibrary.

## Notes

- `touches` was widened to the new differential and unit test files and to Fd.md, which the criteria need. `FdGlobalIgnoreFilesTests.cs` did not change.
- The differential tests of the first criterion are in a class of their own beside `FdDifferentialTests`, because they compare whole, sorted lists.
- Of a switch and the one that undoes it, the last given wins, but `--no-hidden` and `--ignore` win over `-u` in either order: clap works out
  `-H` and `-I` from `-u` only when neither was given. So `FdOptions` keeps what was given apart from what follows from it.
- Also corrected: after `-I --nope`, clap's usage line leaves out `--no-ignore`, because it counts the `--ignore` it suggests as given.
- `--ignore-file` beside each switch was not compared: `snip find` does not take that option yet.
- Bulk comparison with fd 10.5.2: exit code, sorted output and errors of 8,128 command lines. The tree has a repository, a nested one, a worktree, a
  submodule, a folder outside any repository and ignore files of every kind, and 12 places to search from. The cases: every ordered choice of up to three of
  the 12 switches from two places and every unordered one from the other ten (5,920), combined and repeated short forms and refused forms (432), no
  global files, `GIT_DIR` set to a repository and to nothing, and `GIT_CONFIG_GLOBAL` (156 each), usage errors (1,152).
  It was run on Windows and on Linux (x64): no difference on either. Not run on macOS. `FdIgnoreSwitchDifferentialTests` keeps a small set of these.
  Afterwards two methods were split to meet the complexity gate, with no change in behaviour meant; the unit tests and the Windows differential tests ran again.
- Fd differential tests: Windows 192 passed, 0 failed, 3 skipped; Linux container 184 passed, 0 failed, 11 skipped (the help at a real terminal).
- Still different: after `-a --relative-pat`, fd's usage line leaves out `--absolute-path` and snip's does not, until `--relative-path` is ported with `Undoes`.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: bcaa17e9 af778b9c c41a78d9 b2475260.
- 2026-12-24: Doing -> Done. snip find takes fd's switches for ignore files and those that undo them, as fd 10.5.2 does.
