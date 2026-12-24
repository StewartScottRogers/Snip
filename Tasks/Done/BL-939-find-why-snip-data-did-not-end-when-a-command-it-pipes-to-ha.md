---
id: BL-939
title: Find why snip data did not end when a command it pipes to had gone on Windows
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerPipedCommandDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-939 — Find why snip data did not end when a command it pipes to had gone on Windows

## Goal

`snip data` on Windows always ends when a command it pipes to has gone without reading, as it does in nearly every run now.

## Context

Integration run 51652059498 (5078e42e, windows-latest, 2026-12-24): two tests of `MillerPipedCommandDifferentialTests` failed after 100 s and 115 s.

- `Run_CommandReadsNothingOf100000Records_FailsAsMlrDoesAtLast`, row `tee -p "exit 0" then put -q "end{print NR}"` over 100,000 records of `seqgen`.
- `Run_CommandReadsNothingOf100000Records_LosesNothingElse`, `-I put -q 'tee | "exit 0", $*; tee > "f", $*; print | "sort", $a; emit {"b": 1}' p`.

`RunAsync` gives snip 90 s and then kills it, so snip did not end in that time; the same rows take seconds otherwise, and the four other rows passed in the same run. The message in the log is only that
of the clean-up: `RunSnipInFolderAsync` deletes the folder while a killed process still holds it, and that `IOException` replaces the first one. The second log names `mlr-in-place-1352618974` as
still held. Both tests passed in run 51644978602 (026a0eda), and nothing of Miller changed in between, so it happens now and then. BL-674 (2548316b) added them; ADR-0359 describes `CommandInput`.
Whether snip hangs for good or was only very slow is not known. BL-872 is about the same class on Linux.

## Acceptance criteria

- [x] A failing run of these tests reports its own error, with what snip had written until then, and not that of the clean-up.
- [x] Notes state the cause, with a way to make it happen that was run on Windows, or the number of runs under load that did not show it.
- [x] If snip can wait for ever, a unit test that failed before pins that it ends, and each row runs 50 times in a row on a busy Windows computer without a failure.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

**Cause: not proven.** No way was found in which the `snip` executable waits for ever. The CI failure was not seen again, and its log cannot tell a wait from a slow run, because the clean-up hid what the test knew. The likeliest cause is a runner too busy for the 90 s: the failing run took 5 min 37 s for this test assembly, the passing one 1 min 43 s, and the two tests ended 10 s and 25 s after their limit. Against it: with this assembly on 4 processors beside 90 busy threads, which also took 5 min 25 s, these rows took no more than 41 s.

What was run on Windows, with the command lines of the tests:

- About 1,130 runs, all of which ended: `tee -p` 349, `-I` 261, `print` 176, `tee |` 175, `dump` 86, `emit` 86. Up to 6 ran at once, partly on 4 processors beside 6 to 24 busy threads, where the longest took 26 s.
- The first run of all, `tee -p` with a snip that had just been built, took 53 s; the next took 2 s. Where the time went was not seen, and a second new copy did not do it again.
- A way to pass 90 s: with snip and its commands held to 0.3% of the processors (a job object, 22 processors), the `-I` row took 103 s, having had 0.9 s of processor time after 91 s, and then ended as it should. `tee -p` took 33 s.

The guess that another child holds the pipe's reading end:

- Not in the `snip` executable. It starts one program at a time, and each gets only its own handles.
- True in a .NET program that starts programs on several threads: 3 of 101 `tee -p` runs waited for a program that another thread had started, until that one ended. That is BL-940. It cannot have caused this failure, since the tests start `snip.exe`.

What changed is the test only; no library did, so `Measure-CodeQuality.ps1` has nothing to measure. A run that does not end in 90 s now fails with its processor time, what its threads wait for and what it wrote. Seen by setting the limit to 1 s for one run: all six failed with that text. A thread in `Executive` waits for the pipe; one that is `Ready` or `Running` is only slow. The output is read on threads of its own, so the limit no longer depends on the test host's thread pool. The limit is still 90 s and nothing is retried.

The third criterion's condition was not met for the executable, so there is no new unit test; each row did run more than 50 times on the busy computer.

If it fails again, start from that text. BL-872 stays open: nothing here explains it.

`KnownDifferences.txt` also got six lines for BL-758 and BL-915, at the coordinator's request.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 3c914319 f4123085 a2e42711 45a3a303.
- 2026-12-24: Doing -> Done. Cause not proven: about 1,130 runs of snip on a busy Windows computer all ended; a failing run now reports its own error and state. BL-940 filed.
