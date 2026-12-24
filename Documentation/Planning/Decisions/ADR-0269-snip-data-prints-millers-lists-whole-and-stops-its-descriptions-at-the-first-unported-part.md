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
- **A description stops at the first unported part.** `help file-formats` prints the entries before it, then answers
  `snip data: the dkvpx format is not yet ported from Miller.`, exit 2. `-L` and `help verb` do the same for a verb, but every
  verb is ported. They ask the verb and format catalogues, so each becomes mlr's bytes by itself when the last port lands.
- **The help about main flags stops the same way (BL-698).** `-g`, `help flags`, a section such as `help csv/tsv-only-flags` and
  `help flag <name>` print what comes before the first unported flag, then answer
  `snip data: main flag --bz2in is not yet ported from Miller.`, exit 2. A flag is unported when a run with it answers so:
  the help parses the flag and asks `MillerUnportedOptions` and the format catalogues, so there is no list to keep.
- **A search stops the same way (BL-695).** `help <name>...` and `help find <text>...` look for each word among the main flags, verbs,
  functions and keywords, in that order, print what they find up to the first unported part, and then answer that it is not yet ported,
  exit 2. They ask what the bullets above ask, so there is no list to keep. As in mlr, `find` looks at names only, says "No help found"
  when only flags match, and prints the flags twice that mlr's table has twice (`--c2m`).
- **A topic wholly about unported parts stays not yet ported:** `auxents` and `terminals`; so do the hidden topics mlr makes its documents
  with (BL-697). Any other word is a name to search for, so `MillerHelpTopics.NotYetPortedTopics` lists these. A unit test fails when
  one of them is answered and still listed, or when a topic of `help topics` is neither answered nor listed.
- **`next` is described.** Its usage says it works in `mlr script` only. Snip has the function and answers for it what mlr's
  `put` answers, so `-F` is complete.
- **The texts are assets in a library of their own,** `Snip.Miller.Help`: 85 KB of text that changes only with the pinned
  version. Function names, classes and order come from `MillerFunctionNameTable`, colour names from `MillerColorNames`, and flag
  aliases and separator names from the tables the command line is parsed with, so there is no second list to keep. A flag's
  description stands beside its name in the asset; a unit test fails when the asset and the parser's table name different flags.
  The keyword list is Miller's help table, which differs from the lexer's keywords.

## Consequences

- `snip data -L` gives mlr's bytes since bar, bootstrap-ci, histogram and sparkline were ported.
- `snip data -g` ends with exit 2 at `--bz2in`, its fifth flag, until that is ported.
- Porting a verb, format or main flag needs no change to the help.
- mlr prints `-l`, `-f` and `-k` as a paragraph on a terminal; snip prints one name to a line always (BL-697).
