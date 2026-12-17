---
id: BL-043
title: Port fd's owner filter (-o) into Snip.Fd.Filters
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-007]
touches: [Original/Fd/Snip.Fd.Filters.UnitLibrary/OwnerFilter.cs, Original/Fd/Snip.Fd.Filters.UnitLibrary/FilterEntry.cs, Original/Fd/Snip.Fd.Filters.UnitLibrary/EntryFilter.cs, Original/Fd/Snip.Fd.Filters.UnitTests/OwnerFilterTests.cs, Original/Fd/Snip.Fd.Filters.UnitTests/EntryFilterTests.cs, Original/Fd/Snip.Fd.Filters.UnitTests/FilterEntries.cs, Original/Fd/Snip.Fd.Filters.UnitLibrary/OwnerCheck.cs, Original/Fd/Snip.Fd.Filters.UnitLibrary/IAccountLookup.cs, Original/Fd/Snip.Fd.Filters.UnitLibrary/UnixAccountLookup.cs, Original/Fd/Snip.Fd.Filters.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-16
completed: 2026-12-16
---
# BL-043 — Port fd's owner filter (-o) into Snip.Fd.Filters
## Goal

Snip.Fd.Filters decides fd's `-o`/`--owner` filter (`user`, `:group`, `user:group`, `!` negation) for a walked entry.

## Context

fd 10.5.2's `--owner` is Unix-only; measure it with the pinned release on Linux or macOS before pinning
behaviour. BL-007 built the filter library: add the owner's uid and gid to `FilterEntry`, an
`OwnerFilter`, and one check in `EntryFilter` (ADR-0018). Resolving user and group names needs the
platform's lookup, BCL only.

## Acceptance criteria

- [x] `-o` values (name, number, `:group`, `user:group`, `!` negation, invalid values) have unit tests in `Snip.Fd.Filters.UnitTests`.
- [x] Measure-CodeQuality.ps1 passes for Snip.Fd.Filters.UnitLibrary.

## Notes

- Filed by BL-007, which ported the other filters and left `-o` out of its scope.
- Measured fd 10.5.2 (x86_64-unknown-linux-musl, the pinned release) under WSL Ubuntu: `+0`, `00`,
  `4294967295` are numbers; `4294967296`, `0x0`, ` 0`, `!!0` fall to name lookup and fail; `!`, `!:`,
  `:!` fail on an empty name; two colons fail; `""` and `:` give no filter; `-1` is taken by clap as
  a missing value (a command-line matter, left to BL-044). Every message is pinned in OwnerFilterTests.
- Design (ADR-0019): `OwnerFilter.TryParse` takes an `IAccountLookup` seam so tests use a fake;
  `UnixAccountLookup` calls libc `getpwnam`/`getgrnam` by P/Invoke and is `[ExcludeFromCodeCoverage]`
  with a justification, as Snip.Walk's `UnixFollowedFile` is. `FilterEntry` gains optional init
  `UserId`/`GroupId` rather than positional parameters, so existing callers stay unchanged; an entry
  whose owner is unknown passes no owner check.
- Touches widened with new files only (OwnerCheck.cs, IAccountLookup.cs, UnixAccountLookup.cs: one
  public type per file) and the library's CLAUDE.md, which said `-o` was not ported; no other task
  names them. OwnerCheck's tests sit in OwnerFilterTests.cs, the test file this task names.
- Measure-CodeQuality.ps1 -Library Snip.Fd.Filters.UnitLibrary: 100% line, 100% branch, max
  complexity 10, 0 failing members. Full build clean; fast tests green (Snip.Fd.Filters.UnitTests 204
  passed). Tests are pure (fake lookup, no file system), so platform-neutral.
- Follow-up filed: BL-044 wires `-o` into `snip find` (option, clap error frame, uid/gid from the
  walk, `--ai-help`).

## Log

- 2026-12-16: Created.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 7a00c353 3bd4e1bd.
- 2026-12-16: Doing -> Done. Snip.Fd.Filters decides fd's -o owner filter (user, :group, user:group, ! negation, fd's errors) with name lookup through libc
