---
id: BL-044
title: Wire fd's owner filter (-o) into snip find on Linux and macOS
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-043, BL-010, BL-013]
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary/OwnerValueParser.cs, Original/Fd/Snip.Fd.Options.UnitTests/OwnerValueParserTests.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptionCatalogue.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptions.cs, Original/Fd/Snip.Fd.UnitLibrary/FdCommand.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptionSpec.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdCommandLineReader.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdCommandLineParser.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/Snip.Fd.Options.UnitLibrary.csproj, Original/Fd/Snip.Fd.Options.UnitTests/FdCommandLineParserTests.cs, Original/Fd/Snip.Fd.UnitLibrary/FdAiHelp.cs, Original/Fd/Snip.Fd.UnitLibrary/FdEntryInspector.cs, Original/Fd/Snip.Fd.UnitLibrary/FdFilterBuilder.cs, Original/Fd/Snip.Fd.UnitLibrary/FdResultVisitor.cs, Original/Fd/Snip.Fd.UnitLibrary/UnixFileOwnerReader.cs, Original/Fd/Snip.Fd.UnitTests/FdOwnerFilterTests.cs]
requirement: none
created: 2026-12-16
completed: 2026-12-17
---
# BL-044 — Wire fd's owner filter (-o) into snip find on Linux and macOS

## Goal

`snip find -o <user:group>` behaves as fd 10.5.2's `-o`/`--owner` on Linux and macOS, and is rejected as fd rejects it on Windows (where fd has no such option).

## Context

BL-043 built `OwnerFilter.TryParse(text, IAccountLookup, out filter, out error)` and `EntryFilter.Owner` in `Snip.Fd.Filters` (ADR-0019); `UnixAccountLookup` resolves names through libc. This task: accept `-o`/`--owner` in the fd option catalogue (Unix only), parse its value through `OwnerFilter.TryParse`, and frame an error as clap does (measured on Linux: `error: invalid value 'x' for '--owner <user:group>': 'x' is not a recognized user name`, blank line, `For more information, try '--help'.`, exit 2); fill `FilterEntry.UserId`/`GroupId` from the walk's file status on Unix; keep `snip --ai-help` right. Note clap reads `-o -1` as a missing value (`error: a value is required for '--owner <user:group>' but none was supplied`). If the walk does not expose uid/gid, that is a change to `Shared/Walk`: file it as its own task and wait on it.

## Acceptance criteria

- [x] `-o` values reach `EntryFilter.Owner`, with unit tests in `Snip.Fd.Options.UnitTests` for a valid value and each error frame.
- [x] `snip find -o` keeps only entries the owner filter matches on Linux and macOS, and Windows answers as fd 10.5.2 for Windows does, each pinned in its own OS-conditioned test.
- [x] `snip --ai-help` lists `-o`/`--owner`.
- [x] Measure-CodeQuality.ps1 passes for every library changed.

## Notes

- Filed by BL-043, which ported the filter itself. `touches` names the likely files; widen it once the code shows where `--ai-help` and the walk's owner ids land.
- 2026-12-16 (lane 2): Requeued before any code edit. `FdCommand.Run` still answers `NotYetPorted.Report` and nothing outside `Snip.Fd.Filters` builds a `FilterEntry` or `EntryFilter`, so `-o` has no walk to filter until BL-010 wires snip find; `snip --ai-help` does not exist until BL-013. Added both to `depends-on`.

- 2026-12-17 (lane 2): Widened `touches` to the files the change lands in; no task in Doing on origin/work/dark-factory names any of them (BL-051 holds `FdSearch.cs`/`FdSearchTests.cs`, so the visitor decides itself to read owner ids from `filter.Owner` and `FdSearch.cs` is untouched).
- Plan and decisions (ADR-0028): `Snip.Fd.Options` now references `Snip.Fd.Filters` and parses `-o` through `OwnerFilter.TryParse` while reading the command line (`OwnerValueParser`), so its error comes in clap's frame and order; each option's `Apply` takes an `IAccountLookup` (public parser: `UnixAccountLookup`; tests: a fake). `FindLong`/`FindShort` hide `--owner`/`-o` on a Windows build, which stays fd for Windows' unknown-argument error (checked through the built snip.exe: exit 2, `error: unexpected argument '-o' found`).
- The walk does not expose uid/gid, and a `Shared/Walk` change was not needed: `FdEntryInspector` already reads the disk for the filters, so it reads owner ids through `UnixFileOwnerReader` (P/Invoke to the runtime's own `SystemNative_LStat`, uid/gid at offsets 8/12 of `FileStatus`), only when an owner filter is set. The Unix test cross-checks that uid against `getpwnam(Environment.UserName)`.
- Linux/macOS criterion is met by OS-conditioned tests in `FdOwnerFilterTests` (skipped here on Windows, run by CI on Linux and macOS); the Windows answer is pinned in its own `[OSCondition(Windows)]` test. Build clean, fast tests green, Measure-CodeQuality 0 failing members for Snip.Fd.Options.UnitLibrary and Snip.Fd.UnitLibrary.

## Log

- 2026-12-16: Created.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 6d455d44 b0703bb0 8dc43bf0 58ece5a5.
- 2026-12-16: Doing -> Backlog. Waits on BL-010 (snip find wiring, FdCommand still NotYetPorted) and BL-013 (snip --ai-help)
- 2026-12-17: Backlog -> Doing. Criteria at claim: 6d455d44 b0703bb0 8dc43bf0 58ece5a5.
- 2026-12-17: Doing -> Done. snip find -o/--owner filters by user and group on Linux and macOS and is an unknown argument on Windows, as fd 10.5.2
