# ADR-0168 — snip data answers "not yet ported" for Miller's unported verbs, formats and flags

- **Status:** Accepted
- **Date:** 2026-12-18
- **Decided by:** Claude under Stewart's delegation (BL-176)

## Context

BL-176 wires `snip data` from the Miller part libraries. mlr 6.24.0 has 74 verbs; 27 are ported
(Basic, Reshape, Stats, Join, DSL, plus `nothing`). `Snip.Miller.Formats` throws
`FormatNotYetPortedException` for YAML, box, DCF, recutils, gen and dkvpx. `Snip.Miller.Options`
parses every main flag, including some the run does not yet honour (`-I`, `--prepipe`, the
decompression flags, `-S`/`-A`, `--ofmt`, `--load`/`--mload`, `--nr-progress-mod`, `-C`,
`--no-auto-unsparsify`, `--errors-json`, `--time`), and most of Miller's help flags and topics are
not written. The root CLAUDE.md says nothing is described as working before it does, and
`NotYetPorted.Report` answers exit 2 for an unported command.

## Decision

- **Exit 2 with one line.** A Miller verb not yet ported, an unported format, an unported main flag
  and an unported help flag or topic each answer `snip data: X is not yet ported from Miller.` on
  standard error, exit 2, with nothing on standard output. A name Miller itself does not know keeps
  Miller's own `verb "x" not found` error, exit 1.
- **Where it is decided.** An unported verb is answered in pass one (the verb scan), so it comes in
  chain order with Miller's other scan errors. An unported flag is answered before the reader is made;
  an unported format when the reader or writer is made, reader first as mlr checks. A DSL redirect's
  own format (`put --orecutils -q 'tee > stdout, $*'`) is answered when its writer is made, at the
  redirect's first record (BL-421), so batches of output written before then stay written.
- **The run's error policy matches mlr's (measured).** An input that cannot be opened or read stops
  that input only; the others are read, the stream ends (end blocks, the JSON `]`) and the last such
  error is printed, exit 1. A DSL statement's error keeps the output written so far and ends the
  writer; an assertion or verb runtime error loses unwritten output. A writer error (CSV schema
  change) keeps the output written so far. Output is held and written every `--records-per-batch`
  records (500 by default), as mlr's batches are.

## Consequences

- A user sees at once which part of Miller is missing, and a script can tell exit 2 (snip lacks it)
  from exit 1 (Miller's own error).
- Each later port removes a name from the unported lists in `Snip.Miller.UnitLibrary`
  (`MillerUnportedOptions`, `MillerHelp`, `MillerVerbCatalogue`).
