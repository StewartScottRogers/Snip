# ADR-0301: snip search holds a file as one text to match across lines, and bounds the time a search takes

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-479)

## Context

ripgrep's `-U` lets a match cross lines. It then maps the file into memory and searches it as one slice, but only when the
pattern can match what ends a line: `rg -U one` still goes line by line. `--null-data` makes a NUL end each line. Its regex
engine takes time linear in the text, whatever the pattern.

.NET offers two engines. The usual one backtracks, so `(a+)+c` on a line of `a`s takes exponential time, and across lines the
text is a whole file. The other, `RegexOptions.NonBacktracking`, is linear but refuses look-arounds, which snip needs for
`-w`, `--crlf` and some ASCII word boundaries. It also has a defect, measured on .NET 10.0.16: for a few patterns, most of which
start with an optional part, it passes over the leftmost match (`c?b` finds one `b` of `eabbanc`'s two in a longer text). In
100,000 random trials 194 gave other matches than the usual engine, and rg 16.0.0 agreed with the usual one. In 192,000 trials
the two never disagreed on whether anything matches.

## Decision

- `PatternAtomReader` lists what a pattern can match character by character. `NamedTerminator` answers from it both of
  ripgrep's questions: whether some part matches only the terminator, which is refused line by line, and whether a match may hold
  one, without which `-U` searches line by line. As in ripgrep, any anchor counts as matching a line feed, and `-P -U` always
  searches the whole text.
- `WholeTextSearch` is ripgrep's multi-line strategy. The file is read into memory as bytes and as a string. A file of more than
  1,073,741,791 bytes, the longest .NET string, is reported as an error with exit 2, and the other files are searched.
  `--max-bytes` searches the start of such a file. Line by line, memory stays bounded by the longest line, as before.
- `CompiledPattern` asks the linear engine whether a line matches. Where a match is comes from the backtracking engine, for at
  most 5 seconds a search; after that the pattern stays with the linear engine for the rest of the run. A pattern that only the
  backtracking engine can run is given up after 30 seconds: the file is reported and the exit code is 2. For `-P` the message is
  PCRE2's own `match limit exceeded`, which rg prints for the same patterns. Patterns that repeat what can match no text go to neither engine
  (ADR-0385).

## Consequences

- A hostile pattern costs seconds, not hours. `(a|aa)+b\n` on 3,000,000 letters answers as rg does, in about 5 seconds against
  rg's 0.1.
- After those 5 seconds a pattern can meet .NET's defect and miss a match. It needs a pattern that both backtracks without end
  and is one of the few affected.
- `-U` needs three to four times a file's size in memory, where rg maps the file.
- A few small differences from rg remain, in `KnownDifferences.txt` under BL-755.
