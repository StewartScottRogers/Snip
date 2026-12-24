---
id: BL-907
title: List a FILE argument that is not valid UTF-8 in snip list on Linux
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza/Snip.Eza.UnitLibrary, Original/Eza/Snip.Eza.UnitTests, Original/Eza/Snip.Eza.Metadata.UnitLibrary/Reading, Original/Eza/Snip.Eza.Tree.UnitLibrary/FileSystemDirectorySource.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-907 — List a FILE argument that is not valid UTF-8 in snip list on Linux

## Goal

`snip list` on Linux lists a FILE argument whose bytes are not valid UTF-8, as the pinned eza does.

## Context

Measured with eza 0.23.5 on Linux in BL-887 (never read its source, ADR-0003): with a file whose name is `b`, the byte 0xFF and `.txt`, `eza -1 <name>` lists it with exit 0, and `snip list -1 <name>` reports it as missing with exit 2, under every option. .NET decodes arguments as UTF-8 and puts U+FFFD for the byte, so no file has the name. Entries of a listed directory with such names do not fail, but show U+FFFD. `Original/Fd/Snip.Fd.UnitLibrary/FdWalkedEntryForColour.cs` notes the same limit for snip find. A solution shared with other ports is a task of its own in `Shared/`.

## Acceptance criteria

- [ ] A differential test on Linux compares such a file and such a directory as arguments, under `-1`, `-l` and `-T`, byte for byte.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
