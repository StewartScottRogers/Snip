---
id: BL-852
title: Keep snip disk's largest files for --top without sorting them again for each file
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Analysis.UnitLibrary/TopFileList.cs, Original/Gdu/Snip.Gdu.Analysis.UnitLibrary/DiskListingSelector.cs, Original/Gdu/Snip.Gdu.Analysis.UnitTests/DiskListingSelectorTests.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-852 — Keep snip disk's largest files for --top without sorting them again for each file

## Goal

`snip disk --top N` takes time in line with the tree, whatever N is, prints the bytes it prints now, and can be cancelled while it looks for the files.

## Context

Found while doing BL-670. `TopFileList.Add` sorts the whole kept list again for every file that joins it, so the time grows with N times the number of files. Measured on Windows (Release build, 100,000 files of 0 to 299 bytes, a busy computer): `--top 1000` took 6.4 s where gdu 6.0.0 took 1.4 s, and `--top 10000` was stopped unfinished after 90 s where gdu took 58 s. The walk does not look at the cancellation token either, so a call through the MCP server goes on after it is cancelled. A heap, or a binary search for the place, needs no new sort. Which of equal files is kept, and their order, must stay as the tests pin them; BL-606 is about that order.

## Acceptance criteria

- [ ] `--top 10000` over 100,000 files takes at most twice the time of `--top 10`, measured and recorded under Notes, with the bytes it printed before for `--top` 1, 10, 1000 and 5000.
- [ ] A unit test shows that a run cancelled while it looks for the largest files stops.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: 5c63d288 0b03ffd4 96de3cbe.
