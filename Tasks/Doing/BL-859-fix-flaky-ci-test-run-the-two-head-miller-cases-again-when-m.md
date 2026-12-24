---
id: BL-859
title: Fix flaky CI test: run the two-head Miller cases again when mlr itself deadlocks
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerHeadDifferentialTests.cs]
requirement: none
created: 2026-12-24
completed:
---
# BL-859 — Fix flaky CI test: run the two-head Miller cases again when mlr itself deadlocks

## Goal

A deadlock inside mlr 6.24.0 no longer fails `MillerHeadDifferentialTests`, and every answer mlr does give is still compared.

## Context

Found by BL-661 on Linux x64. `Run_AroundHead_MatchesMlr` failed for `put -q '@c+=1;emit $*;end{emit @c}' then head -n 4 then head -n 2 x.dkvp`: mlr wrote `fatal error: all goroutines are asleep - deadlock!` and a goroutine trace, exit 2, where snip gave the two records, exit 0.

The fault is mlr's own and comes and goes. The pinned Linux binary alone, run 12,000 times on 1,000 records of `a=1,b=x` (eight at a time, on a busy computer), ended so 184 times (1.5%) and began its output with the first record the other 11,816 times. The case failed so in both of two full runs of the project on Linux, and in none of twelve runs of its test method alone. CI compares with mlr on Linux, so it can fail there on any run. Other rows with two verbs that stop the input early may meet the same race: check them too.

Only this deadlock may lead to another run. A crash of any other kind, or a difference in what mlr answers, must still fail the test.

## Acceptance criteria

- [ ] When mlr's standard error starts with `fatal error: all goroutines are asleep - deadlock!`, the case runs again, a small fixed number of times; a test shows it with a runner that gives that answer first.
- [ ] The rows with two `head`s pass 200 times in a row on Linux x64, and the task says how often mlr deadlocked.
- [ ] dotnet build is clean and the fast tests are green.

## Notes

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: dbf95d72 eaaf8d6a afa6a2f6.
