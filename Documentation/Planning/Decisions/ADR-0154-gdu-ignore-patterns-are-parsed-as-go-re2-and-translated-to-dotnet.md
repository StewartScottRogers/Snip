# ADR-0154 — gdu's ignore patterns are parsed as Go RE2 and translated to .NET

- **Status:** Accepted; ADR-0263 replaces writing .NET patterns and moves the parser to `Shared/GoRegex`
- **Date:** 2026-12-18
- **Decided by:** Claude under Stewart's delegation (BL-130)

## Context

gdu 6.0.0 compiles `-I` (`--ignore-dirs-pattern`), `-X` (`--ignore-from`) and `-G`
(`--ignore-from-gitignore`) patterns with Go's `regexp` package (RE2 syntax). BL-084 compiled them
with .NET's `Regex`, so a pattern RE2 refuses printed .NET's error text, a pattern .NET accepts but
RE2 refuses (a backreference `(a)\1`, a lookahead `a(?=b)`) was accepted, and several valid RE2
patterns were read differently: `$` is end of text in Go and before a final newline in .NET; `\d`,
`\s`, `\w` and `\b` are ASCII in Go and Unicode in .NET; `.` and classes match a code point in Go and
a UTF-16 unit in .NET; `(?P<name>...)`, `(?U)` and `\z` differ or are missing.

Licence: Go's source is BSD-3-Clause (as recorded in ADR-0103). Go 1.27.4's
`src/regexp/syntax/parse.go`, `perl_groups.go` and `src/unicode/tables.go` (the category alias and
script names) were read; gdu 6.0.0's binary was built with Go 1.27.4. gdu is MIT.

Measured with gdu 6.0.0 on Windows (`gdu -npa -I <pattern> t`): about 110 patterns, each
error message pinned in `GoRegexTranslationTests`. gdu checks each `-I` and `-X` pattern alone, then
compiles them together as `^(?:(p1)|(?:twin1)|...)$`, so an unclosed `\Q` swallows the rest and
the error quotes the whole combined pattern. `-G` lines are checked one by one, with gdu's
`invalid pattern "..." on line N of FILE:` prefix. gdu's `-I` splits its value on commas (cobra's
string slice), so a pattern such as `x{2,1}` reaches the parser as two patterns.

## Decision

- `Filters/GoRegex/GoRegexTranslation` ports Go's parser (`parse`, `parsePerlFlags`,
  `parseRepeat`, `repeat`, `repeatIsValid`, `parseRightParen`) step for step, so every pattern is
  accepted or refused as Go does, with Go's `ErrorCode` text and the same quoted part
  (`GoRegexSyntaxException`). While parsing it writes an equivalent .NET pattern: captures become
  `(?:...)`, `^`/`$` become `\A`/`\z` (or `(?m:^)`/`(?m:$)` under `(?m)`), `\b` and `\B` are ASCII
  lookarounds, quantified pieces are wrapped in `(?:...)`, and `(?U)` swaps greediness.
- Every class (`.`, `[...]`, `\d`, `[:alpha:]`, `\pL`, a literal under `(?i)`) is a set of code
  point ranges (`GoRegexRuneSet`), folded under `(?i)` by case orbits like Go's `SimpleFold`
  (`GoRegexCaseOrbits`, from .NET's invariant case mappings without the Turkish dotted and dotless
  i), negated over 0..U+10FFFF, and written as a .NET BMP class plus surrogate-pair alternatives, so
  it matches one whole code point.
- Unicode general categories and Go's aliases (`\p{Lu}`, `\p{Letter}`, `\p{Any}`, `\p{ASCII}`)
  take their code points from .NET's `CharUnicodeInfo` (Unicode 16 in .NET 10; Go 1.27 is Unicode
  17, so a code point assigned in 17 can differ). .NET has no script data, so a script class
  (`\p{Greek}`), which gdu accepts, is refused with "the Unicode script class `\p{Greek}` is not
  ported yet (BL-305)" until BL-305 builds the tables.
- `IgnoredDirectoryPatternFilter` checks each pattern, then translates the combined `-I`/`-X`
  pattern as gdu builds it, and the `-G` patterns (which `GitignorePatternTranslation` writes in RE2
  syntax and now checks through the same parser) as a second anchored alternative.
- Not mirrored: Go's `ErrNestingDepth` (nesting over 1000) and `ErrLarge` (programs over Go's size
  limit); .NET compiles such patterns.

## Consequences

`-I`, `-X` and `-G` accept and refuse what gdu does, with gdu's messages, and match the same
directories, except for Unicode scripts (BL-305) and the Unicode-version differences above. The
translator lives in Snip.Gdu.Scanner; Miller and ripgrep map .NET's errors onto Go's instead. If a
third port needs RE2, moving it to `Shared/` is its own task (ADR-0004).
