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
completed:
---
# BL-119 — Read eza entry metadata from the file system into EntryMetadata

## Goal

A seam in Snip.Eza.Metadata fills `EntryMetadata` from a real entry: kind, length, the four timestamps, Windows attributes on Windows, and Unix mode, link count, inode, allocated bytes, user and group IDs and names on Linux and macOS.

## Context

BL-092 built `EntryMetadata` and its formatters as pure functions (ADR-0045) and left reading the file system out. eza is EUPL-1.2: never read its source; measure the pinned eza 0.23.5 binary. BCL only: `FileSystemInfo` gives kind, length, times and attributes everywhere and `UnixFileMode` off Windows; links, inode, blocks and owners need `stat` on Linux and macOS (see how `Original/Fd/Snip.Fd.UnitLibrary/UnixFileOwnerReader.cs` and `Shared/Walk/Snip.Walk.UnitLibrary/UnixFollowedFile.cs` read owners, excluded from coverage as Unix-only). Put the reader behind an interface so Render and the command take a fake in unit tests.

## Acceptance criteria

- [ ] An `IEntryMetadataReader` (or similarly named seam) and its system implementation under `Reading/` fill every `EntryMetadata` field the platform gives; Windows leaves the Unix fields null and Linux/macOS leave `WindowsAttributes` null.
- [ ] Unit tests over a temporary directory pin each platform's answer in its own OSCondition test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Metadata.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 2dfaf2e8 fb5c7fbd ef28702d.
