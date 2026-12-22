---
id: BL-036
title: Re-measure Snip.Ignore on the pinned ripgrep 16.0.0 and fd 10.5.2
priority: High
assignee: Claude
pipeline: direct
depends-on: [BL-003, BL-035]
touches: [Shared/Ignore/Snip.Ignore.UnitLibrary, Shared/Ignore/Snip.Ignore.UnitTests, Documentation/Planning/Decisions/ADR-0011-ignore-rules-by-kind-then-nesting.md, Documentation/Planning/Decisions/ADR-0013-global-excludes-file-as-ripgrep-finds-it.md]
lane: no
requirement: none
created: 2026-12-16
completed: 2026-12-21
---
# BL-036 — Re-measure Snip.Ignore on the pinned ripgrep 16.0.0 and fd 10.5.2

## Goal

Snip.Ignore's behaviour is confirmed against the pinned ripgrep 16.0.0 and fd 10.5.2, and corrected where it differs.

## Context

ADR-0011. BL-003 had only ripgrep 15.1.0 and no fd. The cases to repeat are the data rows of `IgnoreDirectoryTests`
and `IgnoreRulesTests`: build each as a small tree in a temporary directory, with HOME, USERPROFILE and
XDG_CONFIG_HOME pointing at an empty one, and list it with `rg --files --sort path` and with `fd`.

`GitGlobalExcludesFileTests` (BL-038, ADR-0013) was measured on 15.1.0 too: repeat its rows with `.gitconfig` and
`git/config` files in those directories, and measure whether fd finds the same file.

## Acceptance criteria

- [x] The versions measured, 16.0.0 and 10.5.2, are recorded under Notes.
- [x] Each case was run on both binaries, and each difference from the tests is listed under Notes.
- [x] Each difference is fixed in Snip.Ignore with a unit test, and its `CLAUDE.md` no longer calls the behaviour provisional.
- [x] Measure-CodeQuality.ps1 passes for Snip.Ignore.UnitLibrary.

## Notes

- Interactive only: the pinned binaries must be installed first. Remove `lane: no` once `Set-DifferentialEnvironment.ps1` reports ripgrep 16.0.0 and fd 10.5.2 as found.
- From BL-035: `GitignoreGlob.Parse` takes a `GlobRules`. Its default suits fd 10.5.2, where `a[/]b` in an ignore file matches `a/b`; rg 16.0.0 needs `GlobRules.Ripgrep16`, where it does not and a 101st nested `{` is an error. Snip.Ignore serves both, so its caller has to choose.
- Measured 2026-12-21. The pinned binaries say `ripgrep 16.0.0 (rev 669cb4c755)` and `fd 10.5.2`; ripgrep 15.1.0 (rev af60c2de9d) ran beside them.
  All ran on Windows, and the pinned two also as the published Linux builds (SHA-256 checked) under WSL, for names Windows cannot hold.
- Every data row of the three test classes was built as a tree and listed by each binary and by Snip.Ignore. Not shown: an unknown home
  directory, the order of `.fdignore` and `.rgignore` (no binary reads both), and files that exist but cannot be read.
- Differences of 16.0.0 from the tests, now under `GlobRules.Ripgrep16`:
  1. Only unescaped spaces come off a line's end: not tabs, no-break spaces or a `\r` at the end of the file. `a\  ` is `a\ `, not an error.
  2. A lone `!` is no rule; it kept everything.
  3. A line that is not UTF-8 is passed over; it ended the file.
  4. Only a leading `~` that ends the path or stands before a separator is the home directory; every `~` was.
- Differences of both pinned binaries from the tests or the library, fixed for every caller:
  1. `GIT_CONFIG_GLOBAL` is read first, and `GIT_CONFIG_SYSTEM` or `/etc/gitconfig` last (15.1.0 reads neither).
  2. A line that is not UTF-8 is an error, kept quiet when it is the only one of a file that is not explicit.
  3. Explicit files' errors come first. Bad lines are reported in git's files outside a repository, and above the root without parent directories.
  4. Two byte order marks are dropped, not one. An empty `commondir` gives no exclude file, and one without a leading dot starts at the working directory.
  5. Global and explicit patterns apply when the walk comes into the working directory from above, or starts at `././s` or, on Windows, `w//s`.
- Afterwards 3,000 random trees, half on Windows and half on Linux, listed by both pinned binaries and by Snip.Ignore gave no difference.
- fd 10.5.2 has none of 16.0.0's four differences. It also matches the working directory itself as an empty path when the walk starts above it.
- Known and left: on Unix fd takes `/w` off the front of `/w2/a`, and reads the root `.//` as `./`; with `--no-ignore-parent --no-ignore-vcs`
  rg reports no errors from above the root unless it follows links; on Windows `**\` means `**/` in both, which is Snip.Globset's (BL-434).
- `touches` gained ADR-0011 and ADR-0013, whose text called the behaviour provisional. Filed BL-433 (`snip find` and the global excludes file) and BL-434.

## Log

- 2026-12-16: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 2584f71f 1e786f5d 477f7ed5 31a77110.
- 2026-12-21: Doing -> Done. Snip.Ignore matches the pinned ripgrep 16.0.0 under GlobRules.Ripgrep16, and fd 10.5.2 by default.
