# ADR-0025 — snip find prints fd 10.5.2's regex parse error text

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-047)

## Context

fd compiles its pattern with Rust's regex crate; snip compiles it with .NET's
`System.Text.RegularExpressions` (`NamePattern`). For an invalid pattern fd 10.5.2 prints, and
exits 1 (measured with the pinned binary on Windows):

```
[fd error]: regex parse error:
    ab(cd
      ^
error: unclosed group

Note: You can search for literal substrings with '--fixed-strings' or literal strings with '--exact' options (instead of a regular expression). Alternatively, you can also use the '--glob' option to match on a glob pattern.
```

.NET raises a `RegexParseException` whose `Error` names the kind and whose `Offset` is where
its parser stopped, which is not always where the regex crate puts its caret.

## Decision

`FdRegexErrorText` (in `Snip.Fd.UnitLibrary`) maps each measured `RegexParseError` kind to the
regex crate's reason and caret span, and `FdSearch` prints that text. Measured kinds:

| .NET `RegexParseError` | fd's reason | Caret |
|---|---|---|
| `InsufficientClosingParentheses` | `unclosed group` | the innermost `(` still open, found by scanning the pattern (escapes and classes skipped) |
| `InsufficientOpeningParentheses` | `unopened group` | the `)` |
| `UnterminatedBracket` | `unclosed character class` | the last `[` |
| `QuantifierAfterNothing` | `repetition operator missing expression` | the operator |
| `UnrecognizedEscape` | `unrecognized escape sequence` | the two characters of the escape |
| `ReversedQuantifierRange` | `invalid repetition count range, the start must be <= the end` | `{` to `}` |

Any other error, and any pattern holding `(?P<` (which `NamePattern` rewrites, shifting
.NET's offsets), keeps the earlier text, `[fd error]: ` plus .NET's message.

## Consequences

The common mistakes print fd's bytes. Errors not yet mapped (look-around, which .NET's
non-backtracking engine refuses with a `NotSupportedException`; patterns the two engines
disagree on, such as `a**`, which the regex crate accepts) are follow-up work, each measured
against the pinned fd before its text is pinned.
