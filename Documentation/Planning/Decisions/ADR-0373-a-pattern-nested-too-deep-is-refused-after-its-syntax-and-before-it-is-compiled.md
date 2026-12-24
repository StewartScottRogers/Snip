# ADR-0373: A pattern nested too deep is refused after its syntax and before it is compiled

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-871)

## Context

The regex crate refuses a pattern with parts in more than 250 others. ADR-0352 gave `snip search` that limit, and
`snip find` a part of it: `snip find` still compiled many patterns that fd refuses. A pattern both too deep and not valid got the error of depth
where the crate names the error of syntax.

Measured with fd 10.5.2 and rg 16.0.0, one level at a time:

| What is nested | fd accepts | rg accepts |
|---|---|---|
| Capturing groups | 250 | 249 |
| Classes | 250 | 249 |
| Repetitions of a repetition | 250 | 249 |
| `(a\|` ... `)`, a choice in each group | 125 | 124 |
| `(a` ... `)`, two things in a row in each group | 125 | 125 |
| `[a&&` ... `]` | 125 | 124 |

- Non-capturing groups and groups with flags count as capturing ones do. Two or more things in a row, a choice, and two or more members of a class
  are a level each; a single character, escape or `[:alpha:]` is none.
- rg puts each pattern in `(?:)`, which is one level. `-w` and `-x` add none.
- An error of syntax anywhere in the pattern comes first, an unbalanced group too. A property that does not exist comes after depth.
- For a pattern with line feeds the error shows numbered lines between two rules of 79 `~`, and names the lines and columns of a part that
  runs over several. Columns count characters.

## Decision

- **`RustPattern.FindNestingRefusal` gives the refusal**, and `snip find` asks it after the translation and before .NET compiles anything. A pattern
  with too few brackets and repetitions to reach the limit is not read a second time.
- **`RustRegexTranslator` reads all of a pattern first**, whatever its depth, names an error
  of syntax in it, and only then refuses its depth. It refuses classes itself. It leaves groups to its caller, because the matcher of
  `snip search` has a check of its own there.
- **`PatternExcerpt` shows the pattern in an error**, on one line or several, for every port that needs it. `snip find` uses it for all its regex errors.

## Consequences

- A pattern of a million levels is refused without a stack overflow: measured in the shared library and with `snip search -f`. No command line can hold one.
- `snip search` still names depth before an unbalanced group, unless classes are what is too deep, and still shows a pattern with line feeds as
  one line. Its matcher was being changed by another task (BL-506); BL-884 does both.
- A group name that is not valid in a pattern that is also too deep gets the error of depth.
- Set operations in classes are still refused as not supported, whatever their depth, unless the classes around them are too deep already.
- With `-g`, fd 10.5.2 ends with a panic (exit code 101) for 300 `{` in one another. `snip find` matches such a glob; a panic is not imitated.
- `snip search -P` does not have PCRE2's limit of 250 groups. 100,000 did not end the process (BL-885).
