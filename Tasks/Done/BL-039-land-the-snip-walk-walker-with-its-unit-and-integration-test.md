---
id: BL-039
title: Land the Snip.Walk walker with its unit and integration tests
priority: High
assignee: Claude
pipeline: direct
depends-on: [BL-003]
touches: [Documentation/Planning/Decisions/ADR-0012-walk-trees-in-steps-over-a-seam.md, Shared/Walk/Snip.Walk.IntegrationTests/DirectoryWalkerOnDiskTests.cs, Shared/Walk/Snip.Walk.IntegrationTests/Snip.Walk.IntegrationTests.csproj, Shared/Walk/Snip.Walk.UnitLibrary/DirectoryItem.cs, Shared/Walk/Snip.Walk.UnitLibrary/DirectoryWalker.cs, Shared/Walk/Snip.Walk.UnitLibrary/DiskWalkFileSystem.cs, Shared/Walk/Snip.Walk.UnitLibrary/ExaminedEntry.cs, Shared/Walk/Snip.Walk.UnitLibrary/FileIdentity.cs, Shared/Walk/Snip.Walk.UnitLibrary/FollowedFile.cs, Shared/Walk/Snip.Walk.UnitLibrary/IWalkFileSystem.cs, Shared/Walk/Snip.Walk.UnitLibrary/IWalkVisitor.cs, Shared/Walk/Snip.Walk.UnitLibrary/OrderedWalk.cs, Shared/Walk/Snip.Walk.UnitLibrary/ParallelWalk.cs, Shared/Walk/Snip.Walk.UnitLibrary/UnixFollowedFile.cs, Shared/Walk/Snip.Walk.UnitLibrary/WalkAction.cs, Shared/Walk/Snip.Walk.UnitLibrary/WalkCandidate.cs, Shared/Walk/Snip.Walk.UnitLibrary/WalkEntry.cs, Shared/Walk/Snip.Walk.UnitLibrary/WalkOptions.cs, Shared/Walk/Snip.Walk.UnitLibrary/WalkProblem.cs, Shared/Walk/Snip.Walk.UnitLibrary/WalkProblemKind.cs, Shared/Walk/Snip.Walk.UnitLibrary/WalkSteps.cs, Shared/Walk/Snip.Walk.UnitLibrary/WalkedDirectory.cs, Shared/Walk/Snip.Walk.UnitLibrary/WindowsFollowedFile.cs, Shared/Walk/Snip.Walk.UnitTests/DirectoryWalkerTests.cs, Shared/Walk/Snip.Walk.UnitTests/DiskWalkFileSystemTests.cs, Shared/Walk/Snip.Walk.UnitTests/FakeFileSystem.cs, Shared/Walk/Snip.Walk.UnitTests/RecordingVisitor.cs, Shared/Walk/Snip.Walk.UnitTests/WindowsFollowedFileTests.cs, Documentation/Planning/Decisions/README.md, Shared/Walk/Snip.Walk.UnitLibrary/CLAUDE.md, Snip.slnx]
requirement: none
created: 2026-12-16
completed: 2026-12-16
---
# BL-039 — Land the Snip.Walk walker with its unit and integration tests

## Goal

Snip.Walk's parallel walker and its tests are built, passing and committed.

## Context

Shared layer (ADR-0004) used by fd, ripgrep, eza, gdu and duff. BL-004's stashed work already holds the library, its
unit and integration tests, ADR-0012 and the `Snip.slnx` line: check it against the criteria below and commit it
rather than writing it again. Coverage and the other quality gates are the follow-up task's.

## Acceptance criteria

- [x] Depth limits, follow/no-follow symlinks, one-file-system, and ignore rules are options of one walker.
- [x] Unit tests run over an injected file-system seam; a `Snip.Walk.IntegrationTests` project covers a real temporary tree.
- [x] `dotnet build` succeeds, and the fast tests and the Snip.Walk integration tests pass.

## Notes

- Split from BL-004.
- Continues the stashed work of BL-004.
- The stash also carries an untracked task file, "Re-measure Snip.Walk on the pinned ripgrep 16.0.0 and fd 10.5.2", whose ID BL-039 is this task's too. Before committing, give that file the ID `task-board.ps1 next-id` prints (file name, `id` and heading) and make its `depends-on` name this task instead of BL-004.

- Renumbered the stray task file to BL-041 (`next-id`) and pointed its `depends-on` at BL-039 instead of BL-004.
- The stashed ignore test used an unclosed `[` as its bad line; BL-037 (8030c0d) made that literal, so the test now uses `{x`, which Snip.Ignore still reports.
- Unit tests use the fake file-system seam (no OS behaviour); the Windows-only path checks carry OSCondition, so CI on Linux and macOS is expected green.
- Measured: Snip.Walk.UnitLibrary 100% line, 100% branch, worst CRAP 8, 0 failing members; Snip.Walk integration tests 2/2 pass; fast tests green.

## Log

- 2026-12-16: Created.
- 2026-12-16: Backlog -> Doing. Criteria at claim: cc1ec5c4 c4908656 52e585f5.
- 2026-12-16: Doing -> Done. Snip.Walk walker, unit and integration tests pass; 100% coverage
