# ADR-0144: jq's regexes translate Oniguruma's Perl_NG syntax into .NET

- Status: Accepted
- Date: 2026-12-18
- Decided by Claude under Stewart's delegation (BL-216)

## Context

jq-1.8.2's `test`, `match`, `capture`, `scan`, `splits`, `split/2`, `sub` and `gsub` are builtin.jq
definitions over one C builtin, `_match_impl` (`f_match`), which compiles the regex with Oniguruma
(`ONIG_SYNTAX_PERL_NG`, UTF-8, `ONIG_OPTION_CAPTURE_GROUP`) and searches with `onig_search`. Snip has
the BCL only, so `System.Text.RegularExpressions` must stand in. Every behaviour below was measured
with the pinned jq-1.8.2 binary on Windows; the tests in `Snip.Jq.Builtins.Strings.UnitTests` pin it.

## Decision

1. **Where things live.** `Snip.Jq.Builtins.Strings` registers the C builtins (`startswith`,
   `endswith`, `split/1`, `trim`, `ltrim`, `rtrim`, `format`, `_match_impl`) through
   `JqStringBuiltins.Register`. builtin.jq's definitions over them (`join`, `ltrimstr`, `rtrimstr`,
   `trimstr`, the regex family, `ascii_downcase`, `ascii_upcase`) are added to Snip.Jq.Evaluator's
   prelude in builtin.jq's text and order (ADR-0139), and bind once the C builtins are registered.
2. **A translator, not a second engine.** `Oniguruma/JqOnigurumaPattern` rewrites the pattern for
   .NET: every capturing group, named or not, becomes `(?<N>…)` numbered from the left as
   Oniguruma numbers them (so `\1`, `\k<name>` and `capture` agree with jq); possessive quantifiers
   become atomic groups; a quantifier on a quantifier (`a**`, `a{1,2}{2}`) gets a group; `{,n}` and
   other non-intervals stay literal; `\x{H…}`, `\xH`, `\0oo`, `\Q…\E`, `\R`, `\N`, `\O`, `\X`,
   `\p{^X}` and POSIX brackets are spelled in .NET terms; an escaped letter Oniguruma gives no
   meaning (`\h`, `\v`, `\u`, `\g`) is the letter; `.` matches a whole surrogate pair. Extended
   mode (`x`, `(?x)`) is applied by the translator, which drops the white space and comments itself.
3. **Modifiers.** `g` all matches; `i` IgnoreCase (culture-invariant); `x` as above; `m` (Oniguruma's
   MULTILINE) is .NET Singleline; `s` changes nothing, since Perl_NG already anchors `^` and `$` to
   the string (`$` also before a final newline, as .NET); `p` is `m`; `n` ignores empty matches
   (each position tried with `\G(?:re)(?!\G)`); `l` takes the longest match from any later
   position (each position and end tried, longest first, earliest on a tie).
4. **The search loop is jq's.** After a match the next search starts at its end; after an empty match
   one UTF-8 byte on. That byte can be inside a character, where Oniguruma finds empty matches too
   (`"é" | [match("";"g")]` has three, at offsets 0, 1, 1). Snip probes those positions by matching
   the pattern, anchored, against the string with the character's remaining bytes standing as
   characters U+0080 to U+00BF, and counts only an empty match there.
5. **Errors.** A pattern Oniguruma refuses raises `Regex failure: ` and Oniguruma's measured message,
   whether the translator or .NET's parser catches it. A .NET parse error with no measured
   counterpart reads `invalid pattern (<RegexParseError>)`.
6. **Formats.** jq-1.8.2 has no `@base32` or `@base32d`; like the binary, they are not valid formats.

## Known differences

Kept on purpose, because .NET has no counterpart and a faithful one would need a hand-built regex
engine: `\K`, `\y`, `\Y` and a negated POSIX bracket or negated POSIX-like property among other class
members are refused with a message naming snip; script properties (`\p{Greek}`) are refused as an
unknown property; Oniguruma's multi-character case folding (`"ß" | test("SS";"i")` is true in jq)
is not done; `\xHH` above 7F is a code point, not a UTF-8 byte; a look-behind of unequal
alternatives (`(?<=a|bc)`) is accepted where Oniguruma refuses it; an astral code point inside a
class, a negated class or `\W`/`\S`/`\D` against an astral character matches one UTF-16 unit; the
`l` modifier compares lengths in UTF-16 units, not bytes; the POSIX-like sets (`alpha`, `punct`,
...) are Unicode general-category approximations; a non-empty match starting inside a character
is not reported; a conditional whose condition is not a group number or name (`(?()a)`) is refused.

## Consequences

- The regex family behaves as jq's for the syntax jq scripts use, with each corner above written
  down; a new difference found later gets a test, a fix or a line here.
- Compiled patterns are cached (up to 256), since a jq program usually tests one pattern against
  every input.
