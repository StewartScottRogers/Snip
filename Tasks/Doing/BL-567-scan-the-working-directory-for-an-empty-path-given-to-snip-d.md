---
id: BL-567
title: Scan the working directory for an empty path given to snip disk, as gdu does
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/SystemScanFileSystem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/SystemScanFileSystemTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-567 — Scan the working directory for an empty path given to snip disk, as gdu does

## Goal

`snip disk ''` scans the working directory and exits 0, as gdu 6.0.0 does, instead of ending with an unhandled exception.

## Context

Found while delivering BL-283 (which did not cause it). Measured on Windows: `gdu -np ''` lists the working directory and exits 0; `gdu -np t ''` prints `Error: directory ...\t is nested in ..., scanning both would count it twice` and exits 1. snip ends both with `Unhandled exception. System.ArgumentException: The path is empty.` from `SystemScanFileSystem.GetFullPath`, because .NET's `Path.GetFullPath` refuses an empty path and Go's `filepath.Abs` returns the working directory. Measure `gdu -np ''` on Linux too if a binary is at hand: gdu may stat the empty path there.

## Acceptance criteria

- [ ] `snip disk -np ''` prints what the pinned gdu prints in the same directory and exits 0.
- [ ] `snip disk -np t ''` prints gdu's nested-directory error and exits 1.
- [ ] A unit test in SystemScanFileSystemTests covers the empty path; dotnet build is clean and the fast tests are green.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 39fca432 ed19f420 a7589a1e.
