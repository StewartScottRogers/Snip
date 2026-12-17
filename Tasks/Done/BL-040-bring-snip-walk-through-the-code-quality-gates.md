---
id: BL-040
title: Bring Snip.Walk through the code quality gates
priority: High
assignee: Claude
pipeline: direct
depends-on: [BL-003, BL-039]
touches: [Shared/Walk/Snip.Walk.IntegrationTests/DirectoryWalkerOnDiskTests.cs, Shared/Walk/Snip.Walk.IntegrationTests/Snip.Walk.IntegrationTests.csproj, Shared/Walk/Snip.Walk.UnitLibrary/DirectoryItem.cs, Shared/Walk/Snip.Walk.UnitLibrary/DirectoryWalker.cs, Shared/Walk/Snip.Walk.UnitLibrary/DiskWalkFileSystem.cs, Shared/Walk/Snip.Walk.UnitLibrary/ExaminedEntry.cs, Shared/Walk/Snip.Walk.UnitLibrary/FileIdentity.cs, Shared/Walk/Snip.Walk.UnitLibrary/FollowedFile.cs, Shared/Walk/Snip.Walk.UnitLibrary/IWalkFileSystem.cs, Shared/Walk/Snip.Walk.UnitLibrary/IWalkVisitor.cs, Shared/Walk/Snip.Walk.UnitLibrary/OrderedWalk.cs, Shared/Walk/Snip.Walk.UnitLibrary/ParallelWalk.cs, Shared/Walk/Snip.Walk.UnitLibrary/UnixFollowedFile.cs, Shared/Walk/Snip.Walk.UnitLibrary/WalkAction.cs, Shared/Walk/Snip.Walk.UnitLibrary/WalkCandidate.cs, Shared/Walk/Snip.Walk.UnitLibrary/WalkEntry.cs, Shared/Walk/Snip.Walk.UnitLibrary/WalkOptions.cs, Shared/Walk/Snip.Walk.UnitLibrary/WalkProblem.cs, Shared/Walk/Snip.Walk.UnitLibrary/WalkProblemKind.cs, Shared/Walk/Snip.Walk.UnitLibrary/WalkSteps.cs, Shared/Walk/Snip.Walk.UnitLibrary/WalkedDirectory.cs, Shared/Walk/Snip.Walk.UnitLibrary/WindowsFollowedFile.cs, Shared/Walk/Snip.Walk.UnitTests/DirectoryWalkerTests.cs, Shared/Walk/Snip.Walk.UnitTests/DiskWalkFileSystemTests.cs, Shared/Walk/Snip.Walk.UnitTests/FakeFileSystem.cs, Shared/Walk/Snip.Walk.UnitTests/RecordingVisitor.cs, Shared/Walk/Snip.Walk.UnitTests/WindowsFollowedFileTests.cs, Shared/Walk/Snip.Walk.UnitLibrary/CLAUDE.md]
requirement: none
created: 2026-12-16
completed: 2026-12-16
---
# BL-040 — Bring Snip.Walk through the code quality gates

## Goal

Snip.Walk.UnitLibrary meets every code quality gate.

## Context

The quality gates of BL-004: 100% line and branch coverage from the fast tests, cyclomatic complexity at most 10 and
CRAP at most 30. Run `Measure-CodeQuality.ps1` and close each gap it reports for Snip.Walk with tests or simpler code.

## Acceptance criteria

- [x] Measure-CodeQuality.ps1 passes.

## Notes

- Split from BL-004.
- 2026-12-16 lane 1: `Measure-CodeQuality.ps1 -Library Snip.Walk.UnitLibrary` already passes on claim (100% line, 100% branch, 60 members, 0 failing, worst CRAP 8); the gaps were closed by BL-039. No code change needed. Build clean, fast tests green (21 test projects).

## Log

- 2026-12-16: Created.
- 2026-12-16: Backlog -> Doing. Criteria at claim: c73dfc7b.
- 2026-12-16: Doing -> Done. Snip.Walk.UnitLibrary passes every code quality gate (100% line and branch, worst CRAP 8)
