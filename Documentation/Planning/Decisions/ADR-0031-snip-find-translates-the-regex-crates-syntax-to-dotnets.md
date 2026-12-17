# ADR-0031 — snip find translates the regex crate's syntax to .NET's

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-052, landed by BL-055)

## Context

fd 10.5.2 reads its pattern with Rust's regex crate. ADR-0029 mapped each .NET `RegexParseError`
kind fd also raises to fd's text, but the two engines still disagree on which patterns are valid:
fd accepts `a**`, `\pZ`, `\x{41}`, `(?U)`, `a{99999}` and text .NET reads as class subtraction,
which .NET refuses; fd refuses `\cA`, `(?#c)`, duplicate capture names, `[a-[b]]`, `a{,3}`, `a{2`,
`\b{x}`, `\12` and `[\d-z]`, which .NET accepts. `NamePattern` used to rewrite only `(?P<` to `(?<`.
Each case was measured against the pinned fd 10.5.2 (`UpstreamVersions.json`).

## Decision

`NamePattern` (`Original/Fd/Snip.Fd.Filters.UnitLibrary`) passes a regex pattern through
`RustRegexTranslator.Translate` before .NET compiles it.

**One left-to-right pass.** `RustRegexTranslator` reads groups, alternation, repetition, escapes and
atoms; `RustClassTranslator` reads each character class; `RustEscapes` reads `\x`, `\u`, `\U`,
`\p`, `\P` and the one-letter escapes; `RustWordBoundaries` reads the word boundary escapes. They
write into a `TranslationBuffer`, which keeps, for every character of the .NET expression, the
index in the pattern it came from, so an offset .NET reports maps back to the pattern as given
(`TranslationBuffer.PatternOffset`).

**Translations**, each to a .NET form that matches the same names:

- a repetition straight after another (`a**`, `a+?*`) wraps the first in `(?:...)`;
- a counted repetition loses the spaces the regex crate allows (`a{ 2 , 3 }` becomes `a{2,3}`);
- `\x`, `\u` and `\U`, fixed width or braced (`\x41`, `\x{41}`, `\U0001F600`), become `\uXXXX`
  (a surrogate pair above U+FFFF); `\pX` becomes `\p{X}`, a braced `\p{...}` is copied;
- `\b{start}`, `\b{end}`, `\b{start-half}`, `\b{end-half}`, `\<` and `\>` become .NET look-arounds;
- `(?P<name>` becomes `(?<name>`; the flags `i`, `m`, `s` and `x` are kept and `U`, `u` and `R` are
  dropped (`U` only swaps greed and the others do not change which names match), so `(?U)` alone
  writes nothing and `(?U:` writes `(?:`;
- in a class, a nested class is united with its parent, an ASCII class such as `[:alpha:]` is
  spelled out, and `[` as a range end is a literal.

**Error paths.**

- What fd refuses and .NET would accept raises `RegexSyntaxException`: the regex crate's reason and
  the spans its carets mark (two spans for a duplicate capture name). Among them: a repetition
  with nothing before it, an unclosed or reversed count, a count that is not a decimal or too
  large, an unknown escape (`\cA`), a backreference (`\12`), an escape cut short, an unknown flag
  (`(?#c)`), a duplicate capture name, an unknown or unclosed special word boundary (`\b{x}`), an
  unclosed class, the regex crate's class range and escape errors (`[\d-z]`),
  and look-around and conditionals, which the regex crate refuses with its own reason.
  `FdRegexErrorText.Describe(pattern, RegexSyntaxException)` writes fd's whole text from it.
- What both refuse is left for .NET: its `RegexParseException` becomes `RegexEngineException`,
  carrying .NET's error kind and its offset mapped back into the pattern, and ADR-0029's mapping
  writes fd's text from that.
- The translator throws `NotSupportedException` for a class construct it does not translate (below);
  `NamePattern` turns it into a `FormatException` and snip prints `[fd error]: ` and why, exit 1.
- Since the translation refuses look-around and conditionals first, a `NotSupportedException` from
  .NET's NonBacktracking engine now means only that the automaton is too large (`a{99999}`, which
  fd accepts), and `NamePattern.Compile` falls back to .NET's backtracking engine.

**Not translated.**

- Class set operations `&&`, `--` and `~~`, and a negated class nested in a negated class: these
  raise `NotSupportedException` with `RustClassTranslator.SetOperationsNotSupported`, a line in
  `Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt`.
- A braced Unicode property name is copied as given; a name the regex crate knows and .NET does
  not (a script such as `\p{Greek}`) is refused by .NET and reported through
  `RegexEngineException`.
- The `x` flag is passed to .NET as it is; where the two engines' extended modes differ (such as
  whitespace inside a class) the difference is not reconciled.

## Why

Matching fd means accepting and refusing the same patterns with the same text. Writing the regex
crate's grammar as a translation onto .NET's engine, base class library only, is far smaller than
a second regex engine, keeps .NET's linear-time NonBacktracking engine where it can, and keeps
every offset traceable to the pattern for fd's carets.

## Consequences

- Most entries ADR-0029 listed as known differences are now gone; what remains of the regex crate's
  syntax is listed above and in `KnownDifferences.txt`.
- A future task translating class set operations extends `RustClassTranslator` and removes its
  `KnownDifferences.txt` line.
