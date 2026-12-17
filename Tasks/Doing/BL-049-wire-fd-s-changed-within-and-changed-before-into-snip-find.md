---
id: BL-049
title: Wire fd's --changed-within and --changed-before into snip find
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-010]
touches: [Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptionCatalogue.cs, Original/Fd/Snip.Fd.Options.UnitLibrary/FdOptions.cs, Original/Fd/Snip.Fd.Options.UnitTests, Original/Fd/Snip.Fd.UnitLibrary/FdFilterBuilder.cs, Original/Fd/Snip.Fd.UnitLibrary/FdEntryInspector.cs, Original/Fd/Snip.Fd.UnitLibrary/FdCommand.cs, Original/Fd/Snip.Fd.UnitLibrary/FdAiHelp.cs, Original/Fd/Snip.Fd.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-049 — Wire fd's --changed-within and --changed-before into snip find

## Goal

`snip find --changed-within <date|dur>` and `--changed-before <date|dur>` (with fd's aliases `--change-newer-than`, `--newer`, `--changed-after`, `--change-older-than`, `--older`) filter entries by modification time exactly as fd 10.5.2 does.

## Context

BL-007 built `TimeConstraint` (parsing and matching, with a `TimeProvider`) in `Snip.Fd.Filters`, but `snip find` never uses it: the options are absent from `FdOptionCatalogue.Slice`, `FdOptions` has no property for them, `FdFilterBuilder.Build` never sets `EntryFilter.Times`, and `FdEntryInspector.Describe` passes `default` as the modification time. BL-017 (the first cookbook recipe, "files changed in the last 24 hours") waits on this. Inject the clock (`TimeProvider`) into the command rather than reading `DateTimeOffset.Now`. Measure fd 10.5.2's error text for an invalid value (`fd --changed-within nonsense`) before pinning it.

## Acceptance criteria

- [ ] `--changed-within` and `--changed-before` and their aliases are parsed into `FdOptions`, each occurrence kept, and an invalid value fails with fd 10.5.2's measured stderr and exit code.
- [ ] `FdFilterBuilder` sets `EntryFilter.Times` from them and `FdEntryInspector` reads each entry's real modification time when a time constraint is given.
- [ ] Unit tests with a fixed `TimeProvider` and files with set modification times cover both options; `snip --ai-help` lists them.
- [ ] `dotnet build` is clean and the fast tests are green; Snip.Fd.UnitLibrary and Snip.Fd.Options.UnitLibrary stay at 100% line and branch coverage.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: cd130c04 cbcecd0d 39fde971 3465bcb5.
