---
id: BL-053
title: snip find quotes a missing search path the way fd does on Windows
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fd/Snip.Fd.UnitLibrary/FdSearchRoots.cs, Original/Fd/Snip.Fd.UnitTests/FdSearchRootsTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-053 — snip find quotes a missing search path the way fd does on Windows

## Goal

snip find prints fd 10.5.2's exact text for a search path that is not a directory on Windows.

## Context

Measured in BL-051 with the pinned fd on Windows: `fd -- x C:\missing` prints `[fd error]: Search path "C:\\missing" is not a directory.` with every backslash doubled (Rust's Debug quoting), while snip prints the path with single backslashes. Check how fd quotes the path on Linux and macOS (Debug quoting escapes quotes and control characters too) and match it; FdSearchRoots.cs writes the message.

## Acceptance criteria

- [x] On Windows the message doubles each backslash as fd 10.5.2 does, checked against the pinned binary, with a unit test in Snip.Fd.UnitTests.
- [x] Platform-neutral tests: a path with a quote or backslash is pinned per platform where fd's answer differs.
- [x] Measure-CodeQuality.ps1 passes for Snip.Fd.UnitLibrary.

## Notes

- Measured fd 10.5.2 (pinned, Windows): `C:\missing` -> `"C:\\missing"`, `a"b` -> `"a\"b"`, tab -> `\t`, U+0001 -> `\u{1}`, apostrophe, `é` and `/` unescaped. fd formats the path with Rust `Debug`, whose OsStr escaping is `char::escape_debug` on Windows and Unix alike, so the answer is the same on every platform and one set of tests pins it; the test paths do not exist on any OS. snip find now gives byte-identical stderr and exit 1 for all three measured paths.
- Decision (default taken): the quoting is a private copy of the escaper in `FdExecErrorMessages.RustDebugQuoted` (internal to Snip.Fd.Exec, outside this task's touches); like it, it treats `char.IsControl` as Rust's non-printable set, which differs only for rare format/unassigned characters.
- Measure-CodeQuality.ps1 -Library Snip.Fd.UnitLibrary: 0 failing members. Full build clean, fast tests green. The CI-on-Linux/macOS side is met by the tests being platform-neutral.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: fbc1945b 55efc8dd 245868ff.
- 2026-12-17: Doing -> Done. snip find quotes a missing search path with Rust Debug escaping, byte-identical to fd 10.5.2
