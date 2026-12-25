---
id: BL-954
title: Print the paths below a bare drive such as Z: as fd and rg do
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Shared/Walk/Snip.Walk.UnitLibrary/WalkSteps.cs, Shared/Walk/Snip.Walk.UnitTests/DirectoryWalkerTests.cs, Original/Fd/Snip.Fd.Output.UnitLibrary/FdPathText.cs, Original/Fd/Snip.Fd.Output.UnitTests/FdPathTextTests.cs, Original/Fd/Snip.Fd.Exec.UnitLibrary/FdPathParts.cs, Original/Fd/Snip.Fd.Exec.UnitTests/FdPathPartsTests.cs, Shared/Walk/Snip.Walk.UnitLibrary/ShownPath.cs, Shared/Walk/Snip.Walk.UnitTests/ShownPathTests.cs, Shared/Walk/Snip.Walk.UnitLibrary/ListedPath.cs, Shared/Walk/Snip.Walk.UnitTests/ListedPathTests.cs, Shared/Walk/Snip.Walk.UnitLibrary/CLAUDE.md, Original/Fd/Snip.Fd.Output.UnitLibrary/FdResultFormatter.cs, Original/Fd/Snip.Fd.Output.UnitTests/FdResultFormatterTests.cs, Original/Fd/Snip.Fd.UnitLibrary/FdSearchRoots.cs, Original/Fd/Snip.Fd.UnitTests/FdSearchRootsTests.cs, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/Selecting/IgnoreFileNames.cs, Conformance/Fd/Snip.Conformance.Fd.IntegrationTests/FdPrintingOptionsDifferentialTests.cs, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests/RipgrepBehaviourDifferentialTests.cs, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests/RipgrepLogDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-954 — Print the paths below a bare drive such as Z: as fd and rg do

## Goal

`snip find` and `snip search` write the paths below a bare drive as fd 10.5.2 and rg 16.0.0 do: `Z:sub\b.rs` for the search path `Z:`.

## Context

On Windows `Z:` is the drive's current folder and `Z:\` its root. `snip find b Z:`, run in a folder of drive Z, lists that folder, as fd does, but
prints `Z:\sub\b.rs` where fd prints `Z:sub\b.rs`. When the current folder is not the root, that names another file, and `-x` and `-X` hand it to their command.
`snip search --files Z:` does the same where rg prints `Z:sub\b.rs`. `WalkSteps` joins the search path and the name with `Path.Join`, which adds a separator after
`Z:`. `Path.Join` is also what makes the full path, from a root that is already full, so only the shown path is wrong.
fd's placeholders must then split `Z:sub` too, which `FdPathText` and `FdPathParts` do not do yet: fd prints `Z:` for its `{//}`, `sub` for `{/}` and `Z:sub` for `{.}`.

## Acceptance criteria

- [x] A unit test in Snip.Walk.UnitTests pins the shown path below a bare drive on Windows, and that of `Z:\`, `Z:.` and `Z:sub` as they are now.
- [x] `snip find` and `snip search --files` print what the pinned fd and rg print for the search path `Z:` in a folder that is not the drive's root.
- [x] Measure-CodeQuality.ps1 passes for Snip.Walk.UnitLibrary.

## Notes

- Found while finishing BL-784. The change reaches every command that walks folders.
- `touches` was widened for these, all of one cause. `ShownPath` holds the join, because rg's names of ignore files need it too
  (`Z:.ignore: line 2: ...`). `FdResultFormatter` paints `Z:` as the parent of `Z:sub`.
- The full path had to change in one case. For `Z:` or `Z:sub` given while the working directory is on another drive, snip walked from the
  root of `Z:`, where fd and rg start from that drive's current folder. With the shown path right, `-x` would then have been given
  the name of a file the walk never saw. `ListedPath.FromWorkingDirectory` starts where Windows does; `-a` uses it too.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 4f8428c8 de24a75e cbc1de9f.
- 2026-12-24: Doing -> Done. Paths below a bare drive are shown as fd and rg show them, and a bare drive is walked from its current folder also when the working directory is on another drive. Probe cases, differential tests and quality gates pass.
