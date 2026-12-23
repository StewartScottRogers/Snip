# ADR-0258: Miller's field verbs carry Go's case tables and share reshape's sort sources

- Status: Accepted
- Date: 2026-12-23
- Decided by Claude under Stewart's delegation (BL-631)

## Context

BL-631 ports altkv, case, regularize, remove-empty-columns, sort-within-records, sparsify, template and unspace. Four points
needed a decision:

- **Letter case.** `case -u`, `-l` and `-t` use the `cases` package of golang.org/x/text (`ß` gives `SS` or `Ss`, a final
  `Σ` gives `ς`, `ǆ` titles as `ǅ`); `-s` uses Go's `strings.ToUpper` and `ToLower`. The pinned mlr uses Unicode 15.0.0 for both.
  .NET has only one-to-one mappings, which leave `ı` and `İ` alone and can follow the machine's Unicode version.
- **Natural order.** `sort-within-records -n` uses facette/natsort with `sort.SliceStable`, as `reshape -S -n` does. natsort can say
  that each of two names precedes the other, so the sequence of comparisons shows in the output.
- **Regexes.** A verb's regex meets names from untrusted input, and .NET's default engine can backtrack exponentially.
- **`template -t`.** mlr reads the file while it parses the command line; the verb contract gives a verb its files only
  when it is constructed, after the whole line was parsed.

## Decision

- **`LetterCase` holds the case data itself**: generated from x/text's Unicode 15.0.0 tables (BSD-3-Clause), checked against the
  pinned mlr on every code point. `WordCaser` follows the package's word rules.
- **`Snip.Miller.Verbs.Fields` compiles `GoStableSort`, `NaturalOrder` and `Utf8Ordinal` from `Snip.Miller.Verbs.Reshape`'s folder**,
  and its tests compile theirs. One source, no reference between verb libraries, no change to a shared layer.
- **`MillerRegex` in `Snip.Miller.Verbs.Contracts` compiles with `RegexOptions.NonBacktracking`.** Matching time is linear in the
  text, as in Go. It refuses lookarounds and backreferences, which Go refuses too, with the same message.
  ADR-0263 replaced that engine with a port of Go's, which keeps both.
- **`template` reads its files when it is constructed.** It reads every `-t` file, even when a later flag replaces the names.

## Consequences

- On 329,019 records of every character below U+20000 in five surroundings and of random text, `case` gives mlr's bytes with each style.
- When mlr moves to a newer Unicode version, the tables are generated again.
- x/text works through long text in pieces and forgets, between two, that it is inside a word. Measured:
  `case -l` on 127 or 128 letters `A` and a `Σ` ends in `σ` in mlr and in `ς` in snip, as shorter and longer text does in both (BL-675).
- When the template file is wrong and a later part of the command line is too, mlr reports the file and snip the other error (BL-674).
