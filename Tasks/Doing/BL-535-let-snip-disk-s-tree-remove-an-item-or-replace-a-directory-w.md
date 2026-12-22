---
id: BL-535
title: Let snip disk's tree remove an item or replace a directory with a new scan
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DiskDirectory.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DiskItem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/DiskDirectoryTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-535 — Let snip disk's tree remove an item or replace a directory with a new scan

## Goal

A scanned DiskDirectory can lose a child or have one replaced, with the totals of every directory above it corrected, as gdu's RemoveFile and UpdateStats do.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. Needed to show the tree after a delete, an empty or a rescan. Hard links are counted once (the scanner's rule): the totals after a change must follow it as gdu's do.

## Acceptance criteria

- [ ] Tests pin sizes, item counts and flags of every ancestor after removing a file, a directory and one of two hard links, and after replacing a directory.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 3785c34f 96de3cbe.
