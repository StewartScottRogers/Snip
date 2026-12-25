---
id: BL-562
title: Print a directory junction's size and target as eza does in snip list
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Eza/Snip.Eza.Metadata.UnitLibrary, Original/Eza/Snip.Eza.Metadata.UnitTests, Original/Eza/Snip.Eza.Render.UnitLibrary, Original/Eza/Snip.Eza.Render.UnitTests, Original/Eza/Snip.Eza.Tree.UnitLibrary/FileSystemDirectorySource.cs, Original/Eza/Snip.Eza.Tree.UnitTests/FileSystemDirectorySourceTests.cs, Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaListedEntries.cs, Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaListingWriter.cs, Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaRealPaths.cs, Original/Eza/Snip.Eza.UnitTests/EzaCommandTests.cs, Conformance/Eza/Snip.Conformance.Eza.IntegrationTests/EzaDifferentialTests.cs, CommandLine/Composition/Snip.Composition.UnitTests/SideEffectAudit/SideEffectCatalogue.cs, CommandLine/Composition/Snip.Composition.UnitTests/SideEffectAudit/UngatedSamples.cs]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-562 — Print a directory junction's size and target as eza does in snip list

## Goal

snip list -l prints a Windows directory junction with size 0 and `-> target`, as eza 0.23.5 does.

## Context

Found in BL-287. With the pinned Windows eza 0.23.5, `eza -l --no-time` on a directory holding an NTFS junction `jct` to `t1` prints `l----  0 jct -> 'C:\...\BL-287'\t1`; snip prints `l----  - jct`, with no size and no target. Measure absolute and broken targets, -T, -X and colour before pinning. eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md): never read its source.

## Acceptance criteria

- [x] A unit test pins the size and target cells of a junction to eza's measured output, and an Integration test compares a real junction with eza on Windows.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Metadata.UnitLibrary passes every gate.

## Notes

From BL-289: snip list now prints `0` for the size of a Windows symbolic link or junction, as eza 0.23.5 does. The target is still BL-347's and this task's.

BL-347 had since shown the target of an ordinary junction. What was left, measured beside eza 0.23.5 (ADR-0408): a junction or directory link whose target is gone, named as a FILE, was opened as a directory and ended in os error 3 (what Snippy reported); a mounted volume, a relative target, a long one and one with `..` or a final dot were printed wrongly; and a stored target of fewer than four characters ended snip with an exception.

`touches` widened: the link was followed in `Snip.Eza.Tree` and `Snip.Eza` too, `Snip.Eza.Render` dropped a prefix eza keeps, the differential test is in `Snip.Conformance.Eza.IntegrationTests`, and the audit of side effects had to learn that `DeviceIoControl` only reads with `FSCTL_GET_REPARSE_POINT`. No other task in Doing names these files.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Snippy met it while writing recipes for the book, so it matters more than was thought
- 2026-12-24: Backlog -> Doing. Criteria at claim: 69e07fe1 ef28702d.
- 2026-12-24: Doing -> Done. snip list prints size 0 and eza's target for every junction, mounted volume and link on Windows, also when the target is gone
