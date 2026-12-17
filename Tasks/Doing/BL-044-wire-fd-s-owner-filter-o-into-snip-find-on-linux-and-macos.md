---
id: BL-044
title: Wire fd's owner filter (-o) into snip find on Linux and macOS
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-043, BL-010, BL-013]
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary/OwnerValueParser.cs, Original/Fd/Snip.Fd.Options.UnitTests/OwnerValueParserTests.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptionCatalogue.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptions.cs, Original/Fd/Snip.Fd.UnitLibrary/FdCommand.cs]
requirement: none
created: 2026-12-16
completed:
---
# BL-044 — Wire fd's owner filter (-o) into snip find on Linux and macOS

## Goal

`snip find -o <user:group>` behaves as fd 10.5.2's `-o`/`--owner` on Linux and macOS, and is rejected as fd rejects it on Windows (where fd has no such option).

## Context

BL-043 built `OwnerFilter.TryParse(text, IAccountLookup, out filter, out error)` and `EntryFilter.Owner` in `Snip.Fd.Filters` (ADR-0019); `UnixAccountLookup` resolves names through libc. This task: accept `-o`/`--owner` in the fd option catalogue (Unix only), parse its value through `OwnerFilter.TryParse`, and frame an error as clap does (measured on Linux: `error: invalid value 'x' for '--owner <user:group>': 'x' is not a recognized user name`, blank line, `For more information, try '--help'.`, exit 2); fill `FilterEntry.UserId`/`GroupId` from the walk's file status on Unix; keep `snip --ai-help` right. Note clap reads `-o -1` as a missing value (`error: a value is required for '--owner <user:group>' but none was supplied`). If the walk does not expose uid/gid, that is a change to `Shared/Walk`: file it as its own task and wait on it.

## Acceptance criteria

- [ ] `-o` values reach `EntryFilter.Owner`, with unit tests in `Snip.Fd.Options.UnitTests` for a valid value and each error frame.
- [ ] `snip find -o` keeps only entries the owner filter matches on Linux and macOS, and Windows answers as fd 10.5.2 for Windows does, each pinned in its own OS-conditioned test.
- [ ] `snip --ai-help` lists `-o`/`--owner`.
- [ ] Measure-CodeQuality.ps1 passes for every library changed.

## Notes

- Filed by BL-043, which ported the filter itself. `touches` names the likely files; widen it once the code shows where `--ai-help` and the walk's owner ids land.
- 2026-12-16 (lane 2): Requeued before any code edit. `FdCommand.Run` still answers `NotYetPorted.Report` and nothing outside `Snip.Fd.Filters` builds a `FilterEntry` or `EntryFilter`, so `-o` has no walk to filter until BL-010 wires snip find; `snip --ai-help` does not exist until BL-013. Added both to `depends-on`.

## Log

- 2026-12-16: Created.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 6d455d44 b0703bb0 8dc43bf0 58ece5a5.
- 2026-12-16: Doing -> Backlog. Waits on BL-010 (snip find wiring, FdCommand still NotYetPorted) and BL-013 (snip --ai-help)
- 2026-12-17: Backlog -> Doing. Criteria at claim: 6d455d44 b0703bb0 8dc43bf0 58ece5a5.
