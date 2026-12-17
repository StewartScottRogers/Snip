# ADR-0028 — snip find maps every regex error kind fd also raises to fd's text

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-051)

## Context

ADR-0026 mapped six .NET `RegexParseError` kinds to fd 10.5.2's `regex parse error:` text; every
other invalid pattern printed `[fd error]: ` and .NET's message. .NET's NonBacktracking engine also
refuses look-around, backreferences and conditionals with a `NotSupportedException`, which carries
no offset. Patterns holding `(?P<` fell back because `NamePattern` rewrites them to `(?<` and so
shifts .NET's offset.

Each kind was measured against the pinned fd 10.5.2 on Windows: the reason and the caret span the
regex crate prints for the smallest pattern .NET raises the kind for.

## Decision

`FdRegexErrorText` maps each kind fd also refuses to the regex crate's reason and span, found from
the pattern as given and .NET's offset (translated back past every rewritten `(?P<`):

- range errors (`invalid character class range`, `invalid range boundary, must be a literal`),
  escape errors (`incomplete escape sequence`, `unrecognized escape sequence`,
  `invalid hexadecimal digit`, `Unicode property not found`, `backreferences are not supported`),
  capture name errors (`invalid capture group character`, `empty capture group name`,
  `unclosed capture group name`), flag errors (`unrecognized flag`,
  `expected flag but got end of regex`), `unclosed group` for a bare `(?`, and
  `decimal literal invalid` for a count too large;
- every conditional error kind, and a `NotSupportedException`, by scanning the pattern for the
  first construct the regex crate refuses that .NET also refuses: look-around (caret under `(?=`,
  `(?!`, `(?<=` or `(?<!`), a backreference `\1`-`\9`, a `\c` escape, or a conditional `(?(`.

Where the regex crate accepts a pattern .NET refuses (`a**`, `\pZ`, `\x{41}`, `(?U)`, a count over
NonBacktracking's automaton limit, .NET class subtraction) there is no fd error text to print, so
snip keeps `[fd error]: ` and .NET's message. Those, and the patterns .NET accepts that fd refuses,
are listed in `KnownDifferences.txt` until snip translates the regex crate's syntax.

## Consequences

Every regex error fd raises for a pattern .NET also refuses prints fd's bytes. The validity
differences between the two engines remain, recorded one per line and left to the syntax
translation follow-up task.
