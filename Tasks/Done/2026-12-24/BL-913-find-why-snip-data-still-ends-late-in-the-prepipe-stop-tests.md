---
id: BL-913
title: Find why snip data still ends late in the prepipe stop tests on Windows
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-719]
touches: [Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerPrepipeDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-913 — Find why snip data still ends late in the prepipe stop tests on Windows

## Goal

It is known whether `snip data` can take more than 45 seconds to stop a `--prepipe` command on Windows, and `Run_CommandThatDoesNotEndByItself_IsStopped` fails only when it does.

## Context

BL-868 found the time went into Windows checking new program files before the command started, and made the test count from the command's own start. Rows still break the limit with that fix in, counted from that start, with the right output and exit code:

| Integration run | Commit | Row | Time |
|---|---|---|---|
| 51605342217 | c11390b7 | fills standard error | 78 s |
| 51624603237 | 36c9d09e | writes for ever, name on the command line | 51 s |
| 51624603237 | 36c9d09e | fills standard error | 49 s |

Runs 51599868229 and 51603428919 passed, the whole project in 17 s. So either Windows also delays libraries that snip loads after the command has started, or snip sometimes stops a command late. That is not known.

## Acceptance criteria

- [x] Notes hold times taken inside snip, from the command's start to the end, for a slow run: libraries loaded, the first record read, the stop asked for, the command ended.
- [x] If snip stops late, that is fixed. If Windows delays it, the test leaves that time out without losing sight of a snip that never stops, shown with a deliberate fault.
- [x] The rows pass three times in a row in a first run after a build on Windows.

## Notes

**Neither snip nor the checking of new libraries: the test's own commands were slow.** `cmd.exe` makes one write per `echo`, and each takes long when
the processor is short. Measured on one Windows computer, 2026-12-24, with times written inside a private copy of snip. The whole test was held
to one processor with four busy threads beside it:

| Command | Run by itself, without snip | Through snip, from the command's start |
|---|---|---|
| 3,000 `echo` lines to standard error, then a record | 64.0 s (0.2 s of processor time) | 51.8 s |
| `writes for ever, name on the command line`, 500 lines | 30.8 s | 14.9 s |
| `writes for ever`, 500 lines | 4.1 and 16.1 s | 16.3 and 13.8 s |

Inside snip, for the 51.8 s run of `fills standard error` (seconds from when snip asked for the command):

| Step | Time |
|---|---|
| Last Snip library loaded | before the command |
| Command started, `System.Numerics.Vectors` loaded meanwhile | 0.4 |
| First record read | 52.4 |
| End of output, pipe closed, `Main` ends | 52.5 |

No stop is asked for in that row, since the command ends by itself. In the rows that need one, snip asked for it 0.5 s after it closed the pipe (the time it
gives a command to end) and had stopped it at most 0.7 s later.

- In a first run of changed libraries they load one by one at about 0.8 s each, all before the command starts, as BL-868 found. The one Snip library loaded later is
  `Snip.Miller.Dsl.Parser`, on another thread; the reading did not wait for it.
- `cmd.exe` puts the file's name inside the loop of `for ... do @echo a=1 & "large"`, so every pass looked for a program called `large` in the whole `PATH`.
- The test's thread pool was not starved: it read each line as it came (2,998 reads for 3,000 lines).
- Concluded, not measured: the CI runs were slow for the same reason. Their logs have no times inside snip.

**The fix is in the test.** Each row first runs snip once with a command that ends by itself, which is not judged, so that the libraries are loaded: without it a first run
after a build took 63 of the 90 seconds the whole run may take. Standard error is filled from a file with `type` (290,000 bytes in large writes, which the test now checks arrived), the loop no longer
runs the file's name, and `--records-per-batch 10` lets the endless rows end after 10 lines instead of 500. The 45 s and 90 s limits are as they were. Under
the same load the new `type` command took 0.2 s through snip. `system`, `exec`, `tee -p` and `split` were not changed: snip was not late.

**Checked on Windows:** the whole Miller differential suite, 2,570 passed, 0 failed, 33 skipped (none of the five rows). Also three copies in a row whose snip libraries had new contents, which Windows treats as a fresh build (BL-868), each run for the first time: 5 of 5 passed each
time, in 49 to 70 s a row with the processor at 100 %. A true first run after a build also passed 5 of 5, before the warm-up was added.
On Linux in a container 5 of 5 passed.

**Deliberate faults, in copies:** a snip that neither closed the pipe nor stopped the command failed `goes on without writing` (59.7 s) and both `writes for ever` rows (90 s,
"snip or something it started still ran"). A snip that gave the command a standard error nobody reads failed `fills standard error` the same way.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 5b18ede5 18611f34 7d3e6c57.
- 2026-12-24: Doing -> Done. snip was not late: the test's cmd.exe commands were slow on a busy processor. The rows now use commands that make few writes, and load snip's libraries first.
