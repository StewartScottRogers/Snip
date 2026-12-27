# ADR-0449: snip json writes lazy repetitions of what can match no text another way, and makes a failure of .NET's engine an error

- Status: Accepted
- Date: 2026-12-25
- Decided by Claude under Stewart's delegation (BL-965)

## Context

In a lazy repetition of what can match no text, such as `(?:a?)+?`, .NET 10.0.16's engine that backtracks loses count. It then finds the wrong match, gives a match that
ends after the text, throws `IndexOutOfRangeException`, never ends, or fills the memory. `"ab---cd" | test("(?>(?:-*)+?-)x")` ended `snip json` with an unhandled
exception. ADR-0385 has the same fault in `snip search`, which simulates such patterns. That simulation knows no atomic groups, back-references or look-arounds, which
jq's patterns can hold.

Measured with 6,000 random patterns, most with such a repetition, against jq 1.8.2: .NET alone failed on 180 and gave another answer on 136. The same patterns with
`{1,2147483646}?` for `+?` failed on 6. It looks as if .NET joins a repetition right inside another to one without a bound: with an assertion between them, 1 failed, on its time limit. Its source was not read. With `RegexOptions.Compiled` none failed, but that
needs code made at run time, which a natively compiled program has not.

## Decision

1. **`X+?`, where X can match no text, becomes `(?:X(?=[\s\S]|\z)){1,2147483646}?`**, `*?` and `{n,}?` likewise. With an upper bound .NET does not lose
   count. The assertion is always true and keeps .NET from joining the repetition to another. `??` and `{n,m}?` get the assertion alone.
2. `JqPatternWriter` does this as it writes the pattern, and `JqEmptyMatchTracker` (since ADR-0483 `EmptyMatchTracker` in `Shared/DotNetRegex`) tells it what can match no text. All other repetitions stay as they were.
3. **An exception .NET throws while it matches, or a match outside the text, is the error** `Regex failure: snip cannot match this pattern: .NET's regular expressions failed on the
   text`. jq words a search that Oniguruma gives up in this form (`Regex failure: retry-limit-in-match over`), so `try`, `?` and `//` treat it alike, and the exit code is 5 when nothing
   catches it. `JqRegexPatience.Ask` catches it, on either thread. A lack of memory, a cancelled run and the time limit keep their own meaning.
4. **Patterns that .NET still matches otherwise are not refused.** They have a repetition with a least number of turns, such as `(a??){2}?`, where .NET lets a turn that matched
   no text end the repetition, and Oniguruma goes on to the next. Nearly all such patterns match rightly, so refusing them would take away more than it saves. `KnownDifferences.txt` has them.

## Consequences

- Of 17,000 random patterns in every builtin that takes one, none ended with a .NET exception or the new error. 48 gave another answer than jq.
- Two of them took longer than 40 seconds, since such patterns can backtrack without end, where jq gives up or remembers what failed. The API and the MCP server can cancel them (ADR-0439).
- Once .NET is right, the rewriting can go. The tests on the matches then still pass without it.
