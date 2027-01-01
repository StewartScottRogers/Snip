# ADR-0586 — A Miller comparison that mlr answers by timing repeats a run that gave a known other answer

- **Status:** Accepted
- **Date:** 2026-12-29
- **Decided by:** Claude under Stewart's delegation (BL-1022)

## Context

mlr 6.24.0 reads, evaluates and writes in goroutines of their own, and ends the process from whichever gets there first. So some failing command lines
have more than one answer. ADR-0576 and ADR-0585 settled single ones as they failed on the Linux integration runner.

To find the rest, every mlr command line the Miller comparisons run on Linux was recorded with its input and files, and each was run again many times
on 1, 2, 4 and 22 processors under load, command lines that fail up to 1,000 times. Beside those ADR-0345, ADR-0451, ADR-0576, ADR-0585 and the
deadlock rows already settle, two more kinds answered in more than one way by timing:

| Command line | Usual answer | Other answers seen |
|---|---|---|
| two bad recutils lines, `--records-per-batch 2` | the second line is named | the first line is named (2 of 71) |
| an assertion that fails after `repeat -n 9000` | no output, one message | no message (up to 22% on one busy processor); the other record named; whole 4,096-byte blocks of output |

Not timing, and left as they are: mlr's messages for some damaged `.zst` files differ between one processor and more, with the same answer in every run
on each; `--time` prints how long the run took; the temporary file of a failed `-I` has a random name; and the file a `tee` had written when a later
assertion ended the run differs, in a test that does not compare written files.

## Decision

- **snip stays as it is**: it gives the answer mlr nearly always gives.
- **One mechanism** (`MillerComparer.AssertMatchesRepeatingOtherMlrAnswersAsync`): a run of mlr that the test recognises as a known other answer is
  repeated, at most `UpstreamRunLimit` runs. snip runs once and is compared byte for byte with the run of mlr that is kept, and the test also pins
  snip's output and message.
- **What is recognised** is exit code 1 with the exact output and message (`IsFailure`: the recutils line, the quote of ADR-0585), or, for the assertion
  rows, a known message or none and output of whole 4,096-byte blocks (`IsOtherLostAssertionAnswer`). The blocks' content is not checked: how far mlr's
  writer got is chance. Such a run is never compared with snip's, only repeated.

Not chosen: running mlr on one processor, where on a busy one the assertion ended without a message in 22% of runs; fewer records in the assertion rows,
which still ended without a message in 3% of runs and would no longer lose output of many pieces; repeating mlr until it agrees with snip, which would
accept whatever snip gave if mlr ever gave it.

## Consequences

- At 3% for each run on four processors, five runs in a row all give another answer about twice in 100 million.
- A command line that answers by timing and was never seen to in these runs is not covered; it is added to its test the same way.
