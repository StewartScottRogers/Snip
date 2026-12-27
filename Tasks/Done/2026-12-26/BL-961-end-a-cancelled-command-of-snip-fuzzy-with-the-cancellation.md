---
id: BL-961
title: End a cancelled command of snip fuzzy with the cancellation every time
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Process.UnitLibrary, Original/Fzf/Snip.Fzf.Process.UnitTests, Original/Fzf/Snip.Fzf.Process.IntegrationTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-25
completed: 2026-12-25
---
# BL-961 — End a cancelled command of snip fuzzy with the cancellation every time

## Goal

A command that `snip fuzzy` runs and that is cancelled always ends its call with `OperationCanceledException`, whenever the cancellation comes.

## Context

Integration run 51753535307 at 070d96a0, Windows: `RunAsync_CancelledAfterItsReaderStoppedReading_EndsTheCommandThatStillPrints (False)` failed after 11 s
with "Expected exception of type OperationCanceledException (or derived) but no exception was thrown". A run past the time limit would have thrown
`TimeoutException`, so `SystemProcessRunner.RunAsync` returned a result although it had been cancelled. The test and the code it covers came with 3254160b (2026-12-24),
and the commits since the last passing run change nothing in `Original/Fzf`. The cause is not known; a race between killing the command and seeing it exit is a guess.
The job stays green with a failed test, but a merge to `master` needs a log without one. Start at `SystemProcessRunner` in `Snip.Fzf.Process.UnitLibrary`.

## Acceptance criteria

- [x] The Notes say what let the call return a result, shown by a test or a program that makes it happen on purpose.
- [x] A test pins the cancellation for that order of events; the existing test is not retried, skipped or given more time.
- [x] The test passes in at least 100 runs in a row on Windows, some of them on a busy machine, and on Linux.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for each library changed.

## Notes

- **The product was wrong, not the test.** On Windows .NET cancels a waiting pipe read from a queued thread pool task (`AsyncOverSyncWithIoCancellation`),
  while `RunAsync`'s registered kill runs inside the cancel itself. On a crowded computer the kill comes first. Both waiting reads then meet the end of the
  output and return 0 instead of being cancelled, and `Process.WaitForExitAsync` returns for an exited process whatever its token says, so the exit code
  became a result. For the printing command the output read must be waiting too, which it is when cmd gets no processor time.
- Shown on purpose with a throwaway program on the real runner: cmd held still and the pool's threads busy at the cancel. Before the fix 25 of 25 calls
  returned a result for each row (True and False). Under plain load a silent command returned one in 17 of 300 calls; the printing one never did here.
- Failed runs: 51753535307 at 070d96a0, row (False), 11,384 ms; 51757658753 at 09cb9961, row (True), 9,642 ms. The cause does not depend on the row.
- Most likely where the 11 s went: starting, not cancelling. Each command holds up to three pool threads (output, error, reader), so with few processors the
  first byte waits for the pool to add a thread. With .NET told of 4 processors and four commands, up to 16 s; with 256 threads allowed at once, 0.2 s.
  Cancelling took under half a second there.
- Rule: a call cancelled before it returns never gives a result, in every output mode, also when the command had ended by itself, could not start or
  its reader failed. Callers read: preview, reload, transforms, `-f` and the finder loop (`execute`) already expect the exception; `become` passes no token.
- A reader's own exception could end a cancelled call before the registered kill had begun, which dropped the kill. Now every way out of a cancelled call kills.
- Fixed on the spot: once the reader has returned, output is dropped without trying the closed pipe again (it threw one exception for each read).
- Runs of the failed test in a row after the fix, none failed: Windows 100 and 150 (12 at once), and 60, 60 and 100 held to 2, 3 and 4 processors; Linux 100 and 300 (24 at once).
- `KnownDifferences.txt` has one line on the late start with few processors. No task filed.

## Log

- 2026-12-25: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: efc86e31 94166bb3 52b031e1 f754234f.
- 2026-12-25: Doing -> Done. A cancelled command of snip fuzzy always ends with the cancellation, also when the kill comes before its reads are cancelled.
