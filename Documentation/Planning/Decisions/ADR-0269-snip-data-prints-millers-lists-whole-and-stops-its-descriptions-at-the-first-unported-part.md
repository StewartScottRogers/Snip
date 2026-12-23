# ADR-0269 — snip data prints Miller's lists whole, and stops its descriptions at the first unported part

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-425)

## Context

mlr 6.24.0's help prints its whole reference: 74 verb usages (`-L`), 266 function usages (`-F`), 55 keyword usages (`-K`),
722 lines about main flags (`-g`) and some fixed topics. ADR-0168 answers "not yet ported" (exit 2) for what snip lacks, and
`help verb` already prints the usages before the first unported verb and then answers so. Some of the other texts also name
verbs, formats, flags and topics snip has not ported. Help must not describe a part as working before it does, and must not
differ from mlr's bytes once the part is there.

## Decision

- **A list of names is printed whole.** `help topics`, `-l`, `-f`, `-k` and the colour lists say what Miller has, as `-l`
  already did. Asking about a name on them that snip lacks answers "not yet ported", exit 2.
- **A description stops at the first unported part.** `-L` and `help file-formats` print the entries before it, then answer
  `snip data: verb bar is not yet ported from Miller.` (or `the dkvpx format`), exit 2, as `help verb` does. They ask the verb
  and format catalogues, so each becomes mlr's bytes by itself when the last port lands.
- **A topic wholly about unported parts stays not yet ported:** `auxents`, `terminals`, `output-colorization` (snip data writes
  no colour) and everything about main flags, which needs the flags' own help texts (BL-694).
- **`next` is described.** Its usage says it works in `mlr script` only. Snip has the function and answers for it what mlr's
  `put` answers, so `-F` is complete.
- **The texts are assets in a library of their own,** `Snip.Miller.Help`: 85 KB of text that changes only with the pinned
  version. Function names, classes and order come from `MillerFunctionNameTable`, and colour names from `MillerColorNames`, so
  there is no second list to keep. The keyword list is Miller's help table, which differs from the lexer's keywords.

## Consequences

- `snip data -L` ends with exit 2 until bar, bootstrap-ci, histogram and sparkline are ported.
- Porting a verb or format needs no change to the help.
- mlr prints `-l`, `-f` and `-k` as a paragraph on a terminal; snip prints one name to a line always (BL-697).
