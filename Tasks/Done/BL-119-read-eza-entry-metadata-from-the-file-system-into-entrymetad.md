---
id: BL-119
title: Read eza entry metadata from the file system into EntryMetadata
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-092]
touches: [Original/Eza/Snip.Eza.Metadata.UnitLibrary/Reading, Original/Eza/Snip.Eza.Metadata.UnitTests/Reading]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-119 — Read eza entry metadata from the file system into EntryMetadata

## Goal

A seam in Snip.Eza.Metadata fills `EntryMetadata` from a real entry: kind, length, the four timestamps, Windows attributes on Windows, and Unix mode, link count, inode, allocated bytes, user and group IDs and names on Linux and macOS.

## Context

BL-092 built `EntryMetadata` and its formatters as pure functions (ADR-0045) and left reading the file system out. eza is EUPL-1.2: never read its source; measure the pinned eza 0.23.5 binary. BCL only: `FileSystemInfo` gives kind, length, times and attributes everywhere and `UnixFileMode` off Windows; links, inode, blocks and owners need `stat` on Linux and macOS (see how `Original/Fd/Snip.Fd.UnitLibrary/UnixFileOwnerReader.cs` and `Shared/Walk/Snip.Walk.UnitLibrary/UnixFollowedFile.cs` read owners, excluded from coverage as Unix-only). Put the reader behind an interface so Render and the command take a fake in unit tests.

## Acceptance criteria

- [x] An `IEntryMetadataReader` (or similarly named seam) and its system implementation under `Reading/` fill every `EntryMetadata` field the platform gives; Windows leaves the Unix fields null and Linux/macOS leave `WindowsAttributes` null.
- [x] Unit tests over a temporary directory pin each platform's answer in its own OSCondition test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Metadata.UnitLibrary passes every gate.

## Notes

- Seam: `Reading/IEntryMetadataReader`, real `SystemEntryMetadataReader`; Windows via `FileSystemInfo` (`WindowsEntryMetadataReader`), Linux/macOS via the runtime shim `SystemNative_LStat` plus libc `lstat` for link and block counts (`UnixFileStatus`), owner names via `getpwuid`/`getgrgid`, and a pure `UnixEntryMetadataBuilder` covered on every platform. Decision in ADR-0062.
- Measured eza 0.23.5 on Windows: `--changed` shows the last write time (file set to 2020 shows 2020), and `-H -i -S` add no columns, so Windows `Changed` = last write time and the Unix fields stay null.
- Linux `Created` is null when the shim says the file system kept no birth time; link and block counts are null on processors other than x64/Arm64 (layout not known) rather than guessed.
- Unix tests are `[OSCondition(Exclude Windows)]` and run only on Linux/macOS CI; the Windows run here passes them as skipped. Platform-neutral criterion met by keeping each platform in its own test; fast tests green here (Metadata.UnitTests 192 passed, 3 skipped).
- Measure-CodeQuality.ps1 -Library Snip.Eza.Metadata.UnitLibrary: 100% line, 100% branch, 0 failing members, worst CRAP 10.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 2dfaf2e8 fb5c7fbd ef28702d.
- 2026-12-17: Doing -> Done. IEntryMetadataReader and SystemEntryMetadataReader fill EntryMetadata from the real file system on Windows, Linux and macOS
