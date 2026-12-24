---
id: BL-859
title: Fix flaky CI test: run the two-head Miller cases again when mlr itself deadlocks
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerHeadDifferentialTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerComparer.cs, Conformance/Harness/Snip.Conformance.UnitLibrary, Conformance/Harness/Snip.Conformance.UnitTests/DifferentialHarnessTests.cs, Documentation/Planning/Decisions/ADR-0345-snip-data-reads-10000-records-on-after-head-is-done-then-stops.md]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-859 — Fix flaky CI test: run the two-head Miller cases again when mlr itself deadlocks

## Goal

A deadlock inside mlr 6.24.0 no longer fails `MillerHeadDifferentialTests`, and every answer mlr does give is still compared.

## Context

Found by BL-661 on Linux x64. `Run_AroundHead_MatchesMlr` failed for `put -q '@c+=1;emit $*;end{emit @c}' then head -n 4 then head -n 2 x.dkvp`: mlr wrote `fatal error: all goroutines are asleep - deadlock!` and a goroutine trace, exit 2, where snip gave the two records, exit 0.

The fault is mlr's own and comes and goes. The pinned Linux binary alone, run 12,000 times on 1,000 records of `a=1,b=x` (eight at a time, on a busy computer), ended so 184 times (1.5%) and began its output with the first record the other 11,816 times. The case failed so in both of two full runs of the project on Linux, and in none of twelve runs of its test method alone. CI compares with mlr on Linux, so it can fail there on any run. Other rows with two verbs that stop the input early may meet the same race: check them too.

Only this deadlock may lead to another run. A crash of any other kind, or a difference in what mlr answers, must still fail the test.

## Acceptance criteria

- [x] When mlr's standard error starts with `fatal error: all goroutines are asleep - deadlock!`, the case runs again, a small fixed number of times; a test shows it with a runner that gives that answer first.
- [x] The rows with two `head`s pass 200 times in a row on Linux x64, and the task says how often mlr deadlocked.
- [x] dotnet build is clean and the fast tests are green.

## Notes

- `touches` widened: a repeat needs a fresh fixture, as a run may leave half-written files, and only the harness writes it. No other task in Doing names those files.
- The repeat is something a case asks for (`DifferentialCase.UpstreamGaveNoAnswer`, at most `DifferentialHarness.UpstreamRunLimit` = 5 runs of the upstream). Only
  `Run_TwoHeads_MatchesMlr` asks, through `MillerComparer.AssertMatchesRepeatingMlrDeadlocksAsync`. mlr's answer counts as the deadlock only with exit code 2,
  nothing on standard output and the exact first line on standard error, as in every deadlock measured.
- How often mlr 6.24.0 deadlocked on Linux x64, 400 runs each, four at a time:

  | Chain | Deadlocks |
  |---|---|
  | `put -q ... then head -n 4 then head -n 2`, 1,000 records (the test's) | 4 |
  | `head -n 4 then head -n 2`, 1,000 records | 276 |
  | `head -n 4 then head -n 2`, 20,000 records | 19 |
  | `head -n 4 then head -n 2 then head -n 1`, 1,000 records | 277 |
  | `put` then one `head`; `head` then `put`; `put` then `head -g` | 0 |
  | `head then head -g`; `head -g then head` | 0 |
  | `head then tee then head`; `put then tee then head` | 0 |
  | `put then nothing`; `head then nothing` | 0 |
  | `head` on three small files; on two large files and a missing one | 0 |
  | `seqgen then head`; `seqgen then tee then head`; `seqgen then head then head`; `--igen tee then head` | 0 |
  | endless standard input: two `head`s; `head then tee then head`; `head then nothing` | 0 |

  Only the first of these that deadlock is a row of the suite, so no other row asks for a repeat.
- 200 runs in a row on Linux x64 (four test processes at a time) of the two rows with two `head`s, `Run_TwoHeads_MatchesMlr` and the endless-input row
  "two heads": all 200 passed, and mlr deadlocked in none of them. With an mlr whose first run was made to deadlock, the test ran it twice and passed; with a
  wrong answer in the second run it failed on that byte; with a deadlock every time it failed after five runs with "the upstream gave no answer in 5 runs".
- The whole Miller differential suite: Windows 2,402 passed, 0 failed, 31 skipped (they need Unix); Linux 2,422 passed, 2 failed, 9 skipped. The two are
  BL-811's rows. mlr deadlocked in neither run.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: dbf95d72 eaaf8d6a afa6a2f6.
- 2026-12-24: Doing -> Done. The two-head Miller test runs mlr again after its own deadlock only, and still compares every answer.
