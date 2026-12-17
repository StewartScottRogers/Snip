---
id: BL-049
title: Wire fd's --changed-within and --changed-before into snip find
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-010]
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptionCatalogue.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptions.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptionSpec.cs, Original/Fd/Snip.Fd.Options.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdFilterBuilder.cs, Original/Fd/Snip.Fd.UnitLibrary/FdEntryInspector.cs, Original/Fd/Snip.Fd.UnitLibrary/FdCommand.cs, Original/Fd/Snip.Fd.UnitLibrary/FdAiHelp.cs, Original/Fd/Snip.Fd.UnitLibrary/FdSearch.cs, Original/Fd/Snip.Fd.UnitLibrary/FdResultVisitor.cs, Original/Fd/Snip.Fd.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-049 — Wire fd's --changed-within and --changed-before into snip find

## Goal

`snip find --changed-within <date|dur>` and `--changed-before <date|dur>` (with fd's aliases `--change-newer-than`, `--newer`, `--changed-after`, `--change-older-than`, `--older`) filter entries by modification time exactly as fd 10.5.2 does.

## Context

BL-007 built `TimeConstraint` (parsing and matching, with a `TimeProvider`) in `Snip.Fd.Filters`, but `snip find` never uses it: the options are absent from `FdOptionCatalogue.Slice`, `FdOptions` has no property for them, `FdFilterBuilder.Build` never sets `EntryFilter.Times`, and `FdEntryInspector.Describe` passes `default` as the modification time. BL-017 (the first cookbook recipe, "files changed in the last 24 hours") waits on this. Inject the clock (`TimeProvider`) into the command rather than reading `DateTimeOffset.Now`. Measure fd 10.5.2's error text for an invalid value (`fd --changed-within nonsense`) before pinning it.

## Acceptance criteria

- [x] `--changed-within` and `--changed-before` and their aliases are parsed into `FdOptions`, each occurrence kept, and an invalid value fails with fd 10.5.2's measured stderr and exit code.
- [x] `FdFilterBuilder` sets `EntryFilter.Times` from them and `FdEntryInspector` reads each entry's real modification time when a time constraint is given.
- [x] Unit tests with a fixed `TimeProvider` and files with set modification times cover both options; `snip --ai-help` lists them.
- [x] `dotnet build` is clean and the fast tests are green; Snip.Fd.UnitLibrary and Snip.Fd.Options.UnitLibrary stay at 100% line and branch coverage.

## Notes

- Widened `touches` with `FdSearch.cs` and `FdResultVisitor.cs` (the clock reaches the filter builder through `FdSearch`, and the visitor tells the inspector when to read modification times) and `FdOptionSpec.cs` (one doc line: `\0` marks an option with no short name). No task in Doing on `origin/work/dark-factory` names them.
- Measured fd 10.5.2 (Windows release): an invalid value prints `[fd error]: '<value>' is not a valid date or duration. See 'fd --help'.` and exits 1; a missing value is clap's "a value is required" error, exit 2. A repeated option keeps only its last value (an invalid earlier one is ignored, exit 0). fd checks search paths first, then `--changed-within`, then `--changed-before`, then the pattern; `FdSearch` now resolves the roots before building the filter to match (it used to report an invalid pattern before a bad search path, unlike fd).
- Decisions: `FdOptions.ChangedWithin`/`ChangedBefore` keep every occurrence (the criterion) and `FdFilterBuilder` uses the last, as fd does. Aliases are found through `FdOptionCatalogue.UpstreamLongNames`: a name with the usage token of a ported option is its alias, which also covers `--maxdepth` (the special case is gone). The clock is `TimeProvider.System` in `FdCommand`'s public constructor and a `FixedClock` in the tests. Modification times are read with `File.GetLastWriteTimeUtc`, only when a time option is given.
- Checked: `snip find` and fd give the same bytes and exit codes for `--changed-before 2021-01-01`, `--newer 1h`, `--changed-within nonsense` and a missing value. Fast tests green; Measure-CodeQuality: Snip.Fd.UnitLibrary and Snip.Fd.Options.UnitLibrary at 100% line and branch, 0 failing members. The tests set times in UTC with a UTC clock, so they are platform-neutral (CI on Linux and macOS).

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: cd130c04 cbcecd0d 39fde971 3465bcb5.
- 2026-12-17: Doing -> Done. snip find filters by --changed-within/--changed-before and their aliases, matching fd 10.5.2
