# ADR-0034 — snip search reads -P (PCRE2) patterns with .NET's regular expressions

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-060)

## Context

ripgrep 16.0.0's `-P`, `--pcre2` reads patterns in PCRE2's syntax: look-around, backreferences and the
rest of Perl's regular expressions that the default regex crate refuses. Snip is base class library only
(no package), so it has no PCRE2. .NET's `System.Text.RegularExpressions` is a backtracking Perl-style
engine whose syntax PCRE2 mostly shares: `(?<=...)`, `(?!...)`, `\1`, `(?<name>...)`, atomic groups
and Unicode properties read the same in both. Measured with the pinned rg
16.0.0: `-P '(?<=f)oo'` finds `oo` in `foo`; `-P 'b(?!ar)'` finds the `b` of `baz` and not of `bar`.

## Decision

`RipgrepMatcher` (`Original/Ripgrep/Snip.Ripgrep.Matcher.UnitLibrary`) passes `-P` patterns to .NET's
regular expressions as they are, without the regex crate translator (ADR-0031): each pattern wrapped as
`(?:...)` and joined with `|`, as ripgrep joins them, then wrapped for `-w` or `-x` and rewritten for
`--crlf`, `--null-data` and `--no-unicode` like the default engine's patterns.

A pattern .NET refuses raises ripgrep's text, `rg: PCRE2: error compiling pattern at offset N: reason`.
`Pcre2ErrorText` maps the .NET error kinds measured against rg 16.0.0 to PCRE2's reason and offset:
a missing `)` and an unclosed `[` (offset at the joined pattern's end), an unmatched `)`, a quantifier
after nothing or after another quantifier, and a reversed class range (offset one before .NET's). Any
other kind keeps .NET's message and offset.

Capture groups are the exception (BL-486): `(?P<name>` is written as `(?<name>`, the spelling .NET knows, and when a
pattern names a group its unnamed groups get explicit numbers, because .NET would number them before the named ones.
`$1` under `-r` and `\1` in the pattern then mean the group they mean in PCRE2. Error offsets are mapped back.

## Consequences

- `-P` searches match as ripgrep's do wherever PCRE2 and .NET share a construct.
- PCRE2-only syntax .NET lacks (`\K`, `(*VERB)` control verbs, `(?|...)` branch reset, `\Q...\E`,
  recursion `(?R)`, callouts) is refused with .NET's reason where rg would accept it, and .NET-only
  syntax (`(?<a-b>...)` balancing groups, class subtraction) is accepted where rg would refuse it. A
  `-P` pattern refused for an unmapped reason shows .NET's message, not PCRE2's. Each is a gap a later
  task closes when a differential case meets it.
