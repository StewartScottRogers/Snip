---
id: BL-743
title: Find out whether snip.exe's zero-byte write at startup can block on a redirected pipe
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [Shared/StandardStreams, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed: 2026-12-24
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

- [x] A measurement on Windows, noted here, starts `snip.exe` with its output on a pipe whose other end has a read waiting, and says whether the zero-byte write blocks.
- [x] If it blocks, a test pins that `snip` still starts and writes its output; if it does not, the notes say how that was shown.
- [x] `Measure-CodeQuality.ps1` passes every gate for each library changed.

## Notes

- A text search of `Hosts`, `CommandLine` and `Shared/StandardStreams` found no zero-byte write in the code that runs at startup. It may be one .NET makes
  itself when it opens the console streams: not checked. Widen `touches` if the cause is elsewhere.

- Seen again by BL-523 on Windows: the first two `snip fuzzy -f` runs after a build passed a 30 second limit while a Docker build ran; two full
  reruns and 40 more runs were clean. Both sightings were the first runs after a build, on a busy computer. So measure that case too: a first
  start slowed by load or by a virus scan of the new files would explain both, and neither has been checked.

- **Answer: no, not with a read waiting on the other end.** Nothing in `Shared/StandardStreams` changed, so there is no new test and `Measure-CodeQuality.ps1` has nothing to measure.
  `touches` gained `KnownDifferences.txt` for one line.

- **Who writes the zero bytes.** The first note above is wrong: for standard output it is Snip's own `WindowsStandardDescriptor.FindOutput`, a `WriteFile` of 0 bytes when `Program.Main` opens a
  redirected output. For standard error it is .NET's `ConsoleHandleIsWritable` in `ConsolePal.Windows.cs` (MIT; read, nothing taken over), which `Console.OpenStandardError` calls.

- **How it was measured.** A probe started a published `snip.exe` (managed, not native AOT) with one stream on the pipe and the other on `NUL`, running a command that writes nothing to the stream under
  test, so that only the zero-byte write reaches it. A process that had not ended after 6 s was asked for each thread's last system call and its handle (`NtQueryInformationThread`), then stopped. The
  processor was about 90% busy. One warm start for each stream on each pipe:
  - Anonymous pipe, with no read waiting, with a read waiting, and full: ended in 0.3 to 0.5 s.
  - Named byte pipe, with a waiting or an overlapped read, and with a buffer of size 0 with and without a read: 0.3 to 0.6 s.
  - Named message pipe: 0.3 to 0.4 s, but the waiting read ended with 0 bytes, which jq does not cause.
  - A real MSYS terminal (mintty, `MSYS=disable_pcon`), both streams on its pipe: nine runs, all ended with their output, the slowest in 7.6 s, the first run of `json`.
  - Git Bash's own `|` into jq, rg, mlr, cat, findstr and snip: 48 runs, no output lost.

- **The one case that blocks** is a read waiting on the same open end that snip was given, as when a two-way pipe is shared. Both streams then stay in `NtWriteFile` on that pipe. Leaving the zero-byte
  write out would not help: jq 1.8.2 stays in `NtWriteFile` there too as soon as it writes (`-n 1`), and only `-n empty` ends. So it is a line in `KnownDifferences.txt`.

- **What the sightings most likely were: the first start after a build.** Five fresh builds were tried, each published to a new folder. In the first, six starts in a row passed 6 s and were stopped, and
  none had a thread in a call on the pipe. The first starts of the others took 59, 69, 59 and 47 s, and the second starts that were timed 1.2, 0.5 and 0.2 s. Three of those four had their output on `NUL`,
  so no pipe is needed for it. Sampled each second, the main thread was in `NtCreateSection` or `NtCreateFile`, waiting (`Executive`), while snip loaded its 90 or so DLLs one by one, for about 0.5 s of
  processor time in all. So it was not short of the processor.
  Before its first start, opening the fifth build's 117 DLLs took 17.5 s and reading them 0.03 s; files of random bytes and the same sizes took 0.03 s to open. So it is not the disk, but something that
  holds each new program file when it is opened. The virus scanner's real-time protection was on and fits that, but the driver that held the files was not identified.

- **What that means for others.** A limit of 20 or 30 s on the first start after a build is too short on such a computer. BL-939's first run after a build (53 s) fits. Its CI failure is not explained: it
  is not known whether GitHub's runner scans, or whether those were first starts. `Executive` in that test's new failure text does not prove a wait for a pipe, since a first start shows it too.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: f32d9fb1 0ce7e2c1 55c6bf00.
- 2026-12-24: Doing -> Done. Measured: the zero-byte write does not block when a read waits on the pipe's other end; the slow first starts after a build come from opening new program files, not from a pipe.
