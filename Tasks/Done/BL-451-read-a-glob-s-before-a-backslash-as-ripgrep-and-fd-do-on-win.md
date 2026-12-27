---
id: BL-451
title: Read a glob's ** before a backslash as ripgrep and fd do on Windows in Snip.Globset
priority: Low
assignee: Claude
pipeline: direct
depends-on: [BL-035]
touches: [Shared/Globset/Snip.Globset.UnitLibrary/GlobCompiler.cs, Shared/Globset/Snip.Globset.UnitLibrary/GlobOptions.cs, Shared/Globset/Snip.Globset.UnitLibrary/GitignoreGlob.cs, Shared/Globset/Snip.Globset.UnitTests, Shared/Globset/Snip.Globset.UnitLibrary/CLAUDE.md, Shared/Ignore/Snip.Ignore.UnitLibrary, Shared/Ignore/Snip.Ignore.UnitTests, Original/Fd/Snip.Fd.UnitLibrary, Original/Fd/Snip.Fd.UnitTests, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-21
completed: 2026-12-27
---
# BL-451 — Read a glob's ** before a backslash as ripgrep and fd do on Windows in Snip.Globset

## Goal

On Windows, `**\` in a glob means what `**/` means, as in ripgrep 16.0.0 and fd 10.5.2, wherever a port asks for it.

## Context

ADR-0009. Found by BL-036's random trees. With `**\` as the only line of a `.ignore` file, both pinned binaries for
Windows ignore every entry and report no error; `Snip.Globset` answers `DanglingEscape`. Upstream takes any separator
of the platform after `**`, and on Windows a backslash is one. The rest of the glob still reads `\` as an escape.
Snip.Globset reads no ambient state, so the platform has to be an option the caller sets. Start in `GlobCompiler`.
Snip.Ignore and the ports then have to pass the option: file that as its own task.

## Acceptance criteria

- [x] `**\`, `/**\`, `a/**\b` and `**\*.txt` were measured on ripgrep 16.0.0 on Windows and on Linux, with the results under Notes.
- [x] An additive option of `GlobOptions`, off by default, gives the Windows results, in unit tests; without it the Linux results hold.
- [x] Measure-CodeQuality.ps1 passes for Snip.Globset.UnitLibrary.

## Notes

- Widened on the launching agent's word to Snip.Ignore and `snip find`, which no task in Doing named. The `snip search` half is a task
  of its own: BL-755, claimed while this ran, names Searcher and Ripgrep.UnitTests, so it was taken out again (ADR-0518).
- Measured with `--ignore-file`, `-g` and `--type-add` on rg 16.0.0 for Windows and for Linux (in a container), over files
  `ab`, `x`, `top.txt`, `a/b`, `a/c.txt`, `a/x/b`, `a/y/z/b`, `d/e.txt`, `d/a/q`:
  - `**\`: Windows matches every path by all three. Linux: "dangling '\'" (an ignore file's line is skipped).
  - `/**\`: Windows: ignore file and `-g` match every path, `--type-add` none. Linux: the same error.
  - `a/**\b`: Windows matches `b` anywhere below `a` (ignore file, `-g`). Linux: `\b` is `b`, so it is `a/**b`: only `a/b`.
  - `**\*.txt`: Windows matches every `.txt` file. Linux: `\*` is a literal star, so nothing matches.
- fd 10.5.2 for Windows gave the same as rg for `--ignore-file` and `-E`.
- A glob of only `**` and separators (`**/**/`) now matches every path, as rg's `--type-add` does; it matched only a trailing `/`.
- Done: 22 affected test projects pass, format clean, quality 0 failing members in Globset, Ignore and Fd. On the first run
  `Create_HostilePatterns_AreRefusedInLessThanASecond` (Snip.Fd.Filters, not changed here) went over its second under load; it
  passed alone and in the second full run. Follow-up: BL-989. No differential or Integration run.

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: 8c82223c 5c874ee3 c83c5726.
- 2026-12-27: Doing -> Done. GlobOptions has the switch; snip find and ignore files read **\ as **/ on Windows. snip search is BL-989.
