---
id: BL-743
title: Find out whether snip.exe's zero-byte write at startup can block on a redirected pipe
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Shared/StandardStreams]
requirement: none
created: 2026-12-23
completed:
---
# BL-743 — Find out whether snip.exe's zero-byte write at startup can block on a redirected pipe

## Goal

It is known, by measurement, whether `snip.exe` can hang at startup when its output is a pipe with a read waiting on it, and it does not.

## Context

Found by BL-734 (ADR-0298). Windows can hold back a query of a pipe's name while a read waits on the same pipe, so the MSYS terminal
check gives up after 5 seconds. The zero-byte write that `snip.exe` already made at startup is reported to be able to block in the same
way, and was left alone. In BL-734's first probe run after a build, one `snip` run did not finish within 20 seconds. It did not recur in
150 stress runs (slowest 2.4 s) or four more probe runs, and its cause is unknown: whether this write caused it is a guess.

## Acceptance criteria

- [ ] A measurement on Windows, noted here, starts `snip.exe` with its output on a pipe whose other end has a read waiting, and says whether the zero-byte write blocks.
- [ ] If it blocks, a test pins that `snip` still starts and writes its output; if it does not, the notes say how that was shown.
- [ ] `Measure-CodeQuality.ps1` passes every gate for each library changed.

## Notes

- A text search of `Hosts`, `CommandLine` and `Shared/StandardStreams` found no zero-byte write in the code that runs at startup. It may be one .NET makes
  itself when it opens the console streams: not checked. Widen `touches` if the cause is elsewhere.

- Seen again by BL-523 on Windows: the first two `snip fuzzy -f` runs after a build passed a 30 second limit while a Docker build ran; two full
  reruns and 40 more runs were clean. Both sightings were the first runs after a build, on a busy computer. So measure that case too: a first
  start slowed by load or by a virus scan of the new files would explain both, and neither has been checked.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: f32d9fb1 0ce7e2c1 55c6bf00.
