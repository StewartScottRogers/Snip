# ADR-0576 — Two Miller comparisons run mlr on one processor, where its answer is fixed

- **Status:** Accepted
- **Date:** 2026-12-28
- **Decided by:** Claude under Stewart's delegation (BL-1009)

## Context

`Run_SeqgenAroundHead_MatchesMlr` and `Run_FilesList_MatchesMlr` each failed a row on the Linux integration runner. snip gave the same answer
there as in every run; mlr 6.24.0 did not. Measured with the pinned release, on the processors named:

| Command line | 22 or 4 processors | 2 processors | 1 processor |
|---|---|---|---|
| `seqgen --stop 1000000000 then head -n 0 then put 'end{print NR}'` | 1000, and 1500 in about 15% | 1500 in 95% (Linux), 10% (Windows) | 1000 (999 of 1000) |
| `seqgen --stop 1000000000 then head -n 2 then put 'end{print NR.…}'` | 1000, and 1500 in 10 to 28% (Linux) | 1500 in 92% (Linux), 24% (Windows) | 1000 (1000 of 1000) |
| `--files` naming two files that do not open | names the last, and the first in 1 to 12% | the last, mostly | the last (1000 of 1000) |

`mlr cat nope1 nope2` varies in the same way without `--files`. `GOMAXPROCS=1` does not fix the count: mlr then mostly gives 1500. With eight
busy loops on its one processor, mlr gave 1500 in 1 run of 100 of each `head` line, and always named the last file.

## Decision

- **snip is right and stays as it is**: it gives the count mlr gives on one processor, and names the file mlr names there.
- **The two comparisons run mlr on one processor** (`OneProcessorUpstreamRunner`): by `taskset` on Linux, and on Windows by taking one processor
  while mlr is started, which it inherits. snip runs as before, and its output and written files are still compared with mlr's byte for byte.
- **A run of mlr that still counts to another batch is repeated** (`MillerComparer.IsOtherBatchCount`, at most `UpstreamRunLimit` runs), as other
  faults of mlr's that come and go are. snip runs once and has to give mlr's other answer.

Not chosen: accepting either answer from mlr, which would no longer hold snip to one; repeating mlr on all processors, which on two would give
1500 five times running in most test runs.

## Consequences

- ADR-0511's "right before what follows `head`, mlr gives the same count in every run" holds on one processor, not on more.
- The two tests do not run beside others.
- macOS has no way here to hold mlr to one processor, so mlr runs as it is given there. The macOS integration job installs no mlr.
