# ADR-0385: snip search simulates a pattern that repeats what can match no text

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-898)

## Context

rg 16.0.0's default engine and .NET part ways when something that can match no text is repeated:

| Pattern | Text | rg finds | .NET 10 finds |
|---|---|---|---|
| `(?:\|a\|aab){0,2}b` | `aabb` | `aabb` | `aab`, `b` |
| `(?:c\|\|ab)+` | `cab` | `cab` | `c`, then no text |
| `(?:c?(?:\|ab))+` | `cab` | `c`, then no text | the same |
| `x(?:\|(?:c*\b)+?){2}?a` | `xa` | `xa` | nothing, with either engine |
| `((?:x\|)+?){2}` | `ab` | no text, at each place | a match that ends after the text |

.NET leaves a repetition after a turn that matched no text. In some lazy repetitions .NET 10.0.16 also loses count of its captures. It then gives a
match that ends after the text, on which `snip search` failed, runs out of memory, or never ends, whatever its time limit
(`((?:x|)+?)*(?:x|)*?|`). .NET 11.0.1 gave none of those matches.

What rg finds fits an engine that follows all ways to match at once: of the ways that come to the same step of the pattern at the same place in the
text, only the first goes on. So a turn is not dropped because it matched no text, as the second and third pattern show, but because it comes back
to a step that was already come to. The regex crate's source was not read.

Writing the pattern otherwise for .NET was looked at first. Copies are enough for `{0,2}`, as `-P` has them (ADR-0034), but not for `+` and `*`:
what a turn may match depends on where in the pattern the turn before it stopped taking text. Written out in full that makes a pattern
explode, and refusing such patterns would refuse many, such as `(a|b*)*`, that were searched for rightly before.

## Decision

- **`SimulatedPattern` finds the matches of an expression that repeats what can match no text**, in `Snip.Ripgrep.Matcher.UnitLibrary/Simulation`.
  It follows all ways at once, in the order they are preferred, in time linear in the text. Every other expression goes to .NET as before
  (ADR-0301); finding out which it is costs one look at the expression.
- **It reads the .NET expression that is otherwise compiled**, not the pattern. So case, classes, line ends and bytes that are not UTF-8 have
  one translation, and .NET still answers which characters and places match a part.
- **Repetitions are written as steps** in this way: `X{2,4}` as `XX(?:X(?:X)?)?`, `X{2,}` as `XX+`, and `X*` as `(?:X+)?` when X can match no
  text. When it cannot, each turn of `X*` comes back to the step at which the first began; the first group of `(?:((?:\B?[^a])*?(?:|))?)*?$`
  on `xc_` shows the difference. The number of steps is bounded by `--regex-size-limit`, which is checked first (ADR-0352).
- **It also answers whether a line matches at all**, since both of .NET's engines can be wrong there too.
- One search may take 30 seconds, as with .NET. After that the file is reported and the exit code is 2.
- **If .NET still fails while it matches**, or gives a match that ends after the text, the file is reported with `snip search cannot match this
  pattern: .NET's regular expressions failed on the text`, and the exit code is 2. No pattern is known that comes to it.

## Consequences

- Compared with rg 16.0.0 on 16,000 random patterns, four ways each (`-on`, `-c`, `-r` with groups, `--json`), 6,000 of them with one of 15 sets of
  options such as `-w`, `-x`, `-v`, `-U`, `--crlf` and `--null-data`: all gave the same but one, on which rg itself ends with a panic. 13,425
  of the patterns repeat what can match no text, 9,193 of those lazily.
- Other patterns take the processor time they took, on 12 MB: `-c needle` 0.72 s (0.75 s before), `-o '(\w+)_(id)=(\d+)'` 2.61 s (2.52 s). A simulated one
  takes two to five times as long as with .NET: `-c '(?:|er){0,2}ror'` 2.64 s (1.17 s), and on 49 MB 14 s (3 s).
- `-P` is not changed: PCRE2 is a backtracking engine with rules of its own, and lazy repetitions of what can match no text stay refused there.
- `snip find` used .NET alone here, and had the wrong matches. Since BL-910 it uses this simulation too, which is in `Shared/RustRegex` (ADR-0495).
