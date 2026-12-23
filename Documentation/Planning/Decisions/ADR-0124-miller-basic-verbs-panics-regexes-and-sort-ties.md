# ADR-0124: Miller's basic verbs answer Go panics with their first line, translate Go regexes to .NET, and sort ties stably past twelve groups

- Status: Accepted; what it says of .NET's regular expressions is replaced by ADR-0263
- Date: 2026-12-18
- Decided by Claude under Stewart's delegation (BL-169)

## Context

`Snip.Miller.Verbs.Basic` ports mlr 6.24.0's cat, head, tail, cut, having-fields, label, rename,
reorder, sort and uniq from `pkg/transformers`. Measuring the pinned binary turned up three places
where Go's runtime, not Miller's own code, decides the bytes:

1. Go panics. `head -n`, `tail -n` and `sort -c` read the argument after the flag before checking
   it is there (`VerbGetIntArg`; sort's unchecked `args[argi]`), so as the last word of the command
   line they panic: `panic: runtime error: index out of range [3] with length 3`, a blank line and
   a goroutine trace with memory addresses, exit 2. `head -n -9223372036854775808` and
   `tail -n -9223372036854775808` panic mid-stream (`index out of range [0] with length 0`).
2. Regexes. `cut -r`, `having-fields`, `rename -r`/`-g` and `reorder -r` compile Go RE2 regexes;
   `rename` prints Go's compile error (`mlr: error parsing regexp: missing closing ): `(``), and
   `rename -g` expands its replacement with Go's `$1`/`${name}` template rules.
3. Sort order. `sort` sorts its groups with Go's `sort.Slice`: insertion sort for twelve or fewer,
   pdqsort (unstable) above. Its comparators can tie (`-c`, `-n`) or disagree with themselves
   (`-t`, whose natsort answers "precedes" for both `01` and `1`), so the algorithm shows.

## Decision

1. A flag-parsing panic answers `VerbParse` with Go's first line, `panic: runtime error: index out
   of range [N] with length N`, counting `N` in Miller's `argv` (program name included), and exit
   code 2; the goroutine trace is left out, since its addresses differ on every run. The mid-stream
   panic on the smallest int is not reproduced: `head` passes every record and `tail` none.
2. Regexes compile with .NET's `Regex` after Miller's `"..."`/`/.../`/`"..."i` unwrapping;
   lookaheads, which RE2 rejects, are rejected with Go's message, and .NET's parse errors for
   missing or unexpected parentheses, an open bracket, nested or argument-less repetition and a
   trailing backslash are given Go's text. Replacements are done by hand: `\0`-`\9` for `rename
   -r`, Go's template expansion and its skipping of an empty match where the last match ended for
   `rename -g`.
3. Twelve or fewer groups are sorted with Go's insertion sort exactly, comparison for comparison;
   more are sorted stably. Natural order is a translation of github.com/facette/natsort's `Compare`
   (BSD-3-Clause, Copyright (c) 2015 Vincent Batoufflet and Marc Falzon), which mlr links.

## Consequences

- Every message and record pinned by `Snip.Miller.Verbs.Basic.UnitTests` matches mlr 6.24.0
  byte for byte, except the panic's trace.
- Past twelve groups, groups that tie (or that `-t` orders inconsistently) may come out in a
  different order from mlr's pdqsort. Porting Go's `pdqsort_func` would close it.
- A regex RE2 accepts and .NET reads differently (`\d` matching non-ASCII digits, `$` before a
  final newline) can match differently; field names rarely hold such text.
