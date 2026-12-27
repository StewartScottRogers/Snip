---
id: BL-959
title: Apply the ignore files above a search path given in another letter case on Windows, in snip search and snip find
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Shared/Ignore/Snip.Ignore.UnitLibrary, Shared/Ignore/Snip.Ignore.UnitTests, Conformance/Fd, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests/RipgrepBehaviourDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Original/Ripgrep/Snip.Ripgrep.UnitLibrary/Selecting, Original/Ripgrep/Snip.Ripgrep.UnitTests/Selecting, Documentation/Planning/Decisions/ADR-0430-the-ignore-files-above-a-search-path-are-those-of-its-real-path.md]
requirement: none
created: 2026-12-25
completed: 2026-12-25
---
# BL-959 — Apply the ignore files above a search path given in another letter case on Windows, in snip search and snip find

## Goal

On Windows `snip search x SRC` and `snip find x SRC`, for a folder named `Src`, skip what the ignore files above it skip by its name, as rg and fd do.

## Context

Found in BL-958 and measured on Windows with the pinned rg and fd. A folder `sub` with `d.txt` has a file `.ignore` beside it that holds `/sub/d.txt`.
`rg --files sub` and `rg --files SUB` both leave `d.txt` out; `snip search --files SUB` lists it. `fd . SUB` and `snip find . SUB` differ in the same
way, and so does `Sub/`. A path typed in another letter case is ordinary on Windows, so ignored files are searched there.

Both upstreams resolve the search path to its real name (Rust's `canonicalize`) before they match the rules of the directories above it.
`IgnoreDirectory.OpenRoot` takes the names from the path as it was typed. The rules of the folder itself are right already.

`canonicalize` resolves links too, so measure a search path that goes through a junction or symbolic link, on Linux as well.

Rarer results of the same step, to take along when they are small and else to note in `KnownDifferences.txt`:

- `Z:.`, `Z:.\` and `Z:.\.`: both upstreams do not apply the anchored rules of the ignore files in that folder; snip does.
- `Z:` with an `--ignore-file`: rg does not match its pattern `Z:/a.txt` with `Z:a.txt`; snip does.
- A server or folder name in another letter case makes snip report a bad line of an ignore file above two search paths twice
  (`\\HOST\s\cur \\host\s\cur`); rg reports it once.
- `\\?\Z:` without a separator: a bad line's file is named `\\?\Z:\\?\Z:\.ignore`, where rg names `\\?\Z:\.ignore`.

## Acceptance criteria

- [x] Differential tests on Windows compare a search path in another letter case, below an anchored rule, with rg 16.0.0 and fd 10.5.2.
- [x] A search path through a link was measured with rg and fd, and snip gives their result.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for Snip.Ignore.UnitLibrary.

## Notes

- The decision and the measurements are in ADR-0430. `touches` was widened by ripgrep's `Selecting`, because rg's names of the files above a search
  path, and which of them it has read already, now follow from the real path (one text rewriting less); by `KnownDifferences.txt`; and by the ADR.
  No other task in Doing names them; lane 7 adds its own lines to `KnownDifferences.txt`.
- Users of Shared/Ignore: `snip find` (through Snip.Walk), `snip search`, and `snip list` (`--git-ignore --code` and `--git`), which opens the top of the
  working tree without parent directories and is unchanged. `snip fuzzy` and `snip duplicates` use Snip.Walk without ignore files.
- Measured on Windows against rg 16.0.0 and fd 10.5.2: 45 lists of search paths with and without `--no-ignore-parent` (other case, junctions, symbolic
  link, `link/..`, loop, UNC, `\\?\`, `\\.\`), 16 more with six other options and `--debug`, a folder above that may not be listed, a linked
  worktree, and a folder kept case-sensitive with `sub` and `SUB`. All equal but what is in `KnownDifferences.txt`. Not measured: Linux and macOS;
  the link tests run there in CI.
- Speed, Release, 14,600 files, median of 12: `search --files -j1` 958 ms before and 942 after, default threads 558 and 588; `find -j1` 1186 and 1030, default threads 862 and 888.

## Log

- 2026-12-25: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: 376028f4 3ccdacf0 19e660fb.
- 2026-12-25: Doing -> Done. Rules above a search path use its real path; rg and fd differential tests pass, quality 100%
