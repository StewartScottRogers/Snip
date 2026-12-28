# ADR-0034 — snip search reads -P (PCRE2) patterns with .NET's regular expressions

- **Status:** Accepted
- **Date:** 2026-12-17, rewritten 2026-12-24 (BL-506), case folding for both engines added 2026-12-24 (BL-899), `\K` and Unicode properties added 2026-12-26 (BL-897)
- **Decided by:** Claude under Stewart's delegation (BL-060, BL-486, BL-506, BL-897, BL-899)

## Context

ripgrep 16.0.0's `-P`, `--pcre2` reads patterns in the syntax of PCRE2 10.45: look-around, backreferences and the
rest of Perl's regular expressions that the default regex crate refuses. Snip is base class library only
(no package), so it has no PCRE2. .NET's `System.Text.RegularExpressions` is a backtracking engine that has most of
PCRE2's constructs, and spells many of them the same.

Until BL-506 a pattern went to .NET nearly as it was typed. That is not safe. .NET reads some PCRE2 patterns as something else
without an error: `[[:upper:]]` as a class of the characters `[:uper` with a `]` after it, `[a-z-[b]]` as a class subtraction,
`\w` as a class with other characters in it, `$` and `^` at other places. The user then gets a wrong answer that looks right.

## Decision

`Snip.Ripgrep.Matcher.Pcre2` reads the whole pattern with a parser of its own, written from PCRE2's documentation and from what rg
16.0.0 was measured to do (PCRE2's source was not read). The pattern is the one ripgrep gives PCRE2: each `-e` in `(?:...)`, joined
with `|`, and wrapped for `-w` or `-x`.

1. `Pcre2PatternReader` and the readers it uses make a tree of `Pcre2Node`. They refuse what PCRE2 refuses, with its text and its
   offset, which counts bytes of UTF-8 in the joined pattern.
2. `Pcre2Checks` makes the checks PCRE2 makes once a pattern is read, in PCRE2's order: the lengths of look-behinds, missing groups,
   the branches of conditions, and the compiled size.
3. `Pcre2ExpressionWriter` writes the tree as a new .NET expression. **Nothing is copied from the pattern**, so nothing in it can come
   to mean something else. Classes are written as the characters measured to be in them; case is written into the classes, because
   .NET's own folding differs; and a look-behind that depends on the direction of matching is written as a look-ahead some
   characters back, because .NET matches look-behinds from their end. A counted loop whose part can match no text is written as
   copies, because .NET leaves a loop after an empty turn: `(?:|a|aab){0,2}b` would match `aab` in `aabb`, where PCRE2 matches it all. After an atomic part in a loop stands something always true, because .NET makes one run of `(?>a+){2}`.
4. A pattern has up to four expressions, each compiled when a text first needs it: for text with characters past U+FFFF, which
   are two characters in .NET, and for text with bytes that are not UTF-8 (ADR-0352).

**What .NET cannot match as PCRE2 does is refused, never approximated**, in the form of ripgrep's own error:
`rg: PCRE2: error compiling pattern at offset N: snip search does not support ...`, with exit code 2. Since ADR-0536 much of
what .NET cannot do is matched by a second matcher of the library's own, so this is left for the constructs neither has.

**Which letters are one when case is ignored comes from a table, `CaseFolding`, for the default engine too.** It is in `Shared/RustRegex`, for `snip find` uses it too (ADR-0501). .NET's regular expressions leave out 50
pairs that rg 16.0.0 folds, such as `s` and `ſ`, `σ` and `ς` or `µ` and `μ`, and its other case functions depend on `InvariantGlobalization`, with which
snip is built, and on the computer's ICU. The table was measured with rg for every code point: 2,938 letters in 1,454 groups, the same with both engines.

- `CaseFoldingRewriter` writes the default engine's expression with all forms of each letter in classes, and it is compiled without `IgnoreCase`. A
  class is folded before it is negated, and `\p{Lu}` holds what is a form of an uppercase letter, as in rg; .NET takes it for all cased letters.
- `BackReferenceText` gives a text one form of each letter before a pattern with a backreference that ignores case is matched, because .NET's
  backreference has the same gaps and there is no other way to write one.
- `-S` heeds case for what Unicode calls uppercase, which is more than uppercase letters: `Ⅰ` and `Ⓐ` too.
- Patterns that turn Unicode off (`--no-unicode`, `(?-u)`) keep .NET's folding in the default engine (BL-505).

A check of classes or case still has to run the built `snip`: unit tests run without `InvariantGlobalization`.

**`\K` is an empty group.** Each `\K` captures one group past all of the pattern's, so that the group holds where `\K` was last passed and going
back takes the capture away. A match is then said to start there; `$0`, `-o`, `-r` and `--json` see that, and the group itself is not one a
replacement can name. As in rg, the next search is from where the match ends, or one character on when the match so shortened is empty.

**Scripts, bidirectional classes and binary properties come from the Unicode Character Database 16.0.0**, PCRE2 10.45's version, under the
Unicode License V3, whose notice THIRD-PARTY-NOTICES.txt carries (ADR-0003). `Update-UnicodePropertyData.ps1` checks the files against
their SHA-256 sums and generates `UnicodePropertyData`. General categories stay .NET's. Each of the 1,146 names tried was compared with rg 16.0.0
on every code point. PCRE2 differs from the data files in these, which snip follows: a script's name alone means its script extensions, but
`Common` and `Inherited` mean the script, also after `scx:`; `Bidi_Mirrored` is the characters BidiMirroring.txt lists; and `bc:c`,
`bc:control`, `bc:m` and `bc:mirrored` name the binary properties. Making a class once for each property keeps a pattern that names one
many thousand times small.

The time limit of ADR-0301 holds for these expressions, and prints PCRE2's own `match limit exceeded`.

## Consequences

- A `-P` search matches what rg's matches, or says that it cannot. Compared with rg 16.0.0 on random patterns and texts, and for every
  class on every code point; what is left differs for the reasons below.
- What .NET cannot match as PCRE2 does is matched by backtracking through the pattern's parts instead (ADR-0536, BL-900): calls and
  recursion, the verbs, non-atomic look-around, the look-behinds and lazy repetitions .NET matches otherwise.
- Refused where rg searches, each for what snip search does not have yet (BL-995):
  - `\C` matches one byte of a character's UTF-8, and snip matches characters, so it has no place in the middle of one.
  - `\X` needs Unicode's rules and data for grapheme clusters, which are not in the repository.
  - Script runs need PCRE2's rules for which scripts and which digits may stand together.
  - `(?[...])` is a syntax of its own, with operators on sets and faults of its own, which the parser does not read.
  - `J` lets two groups have one name, which then stands for whichever matched; a name is one number to the parser and both matchers.
  - `a` and `r` need other forms of the named classes and of case folding within one pattern.
- Also refused: more than 3,000 classes such as `\w` in one pattern, which would take minutes and gigabytes to compile.
- With `--no-unicode` PCRE2 matches bytes and snip characters (BL-901): `.` and `\W` match `é` once where rg matches each of its two bytes. A
  byte past 7F in the pattern as a number, in a class or repeated is refused.
- A backreference that ignores case misses those 50 pairs when the pattern also has one that heeds case, and for a letter of which another part of the
  pattern takes some forms only, as in `(?i)(\w)\1(?-i)σ`.
- In the default engine letters past U+FFFF keep their case (BL-817).
- PCRE2's limits are worked out, not measured, so close to the greatest compiled size rg can decide otherwise, and rg refuses more than about
  a thousand look-behinds of several lengths as too complicated, which snip searches for.
- How rg prints and counts matches it finds again in its buffer is another matter, the same for both engines (BL-755).
