# ADR-0352: snip search refuses patterns by their structure and an estimate of ripgrep's size

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-485)

## Context

rg 16.0.0 refuses, with exit code 2, patterns that `snip search` searched for:

- one that names a NUL byte, unless files are searched as text (`-a`, `--null-data`), because a NUL byte ends the search of a file;
- one whose compiled form takes more than `--regex-size-limit`, 100 MB unless given, such as `\w{500}{5}`;
- one with parts in more than 250 others, which `snip search` and `snip find` accepted, or on which they ended with a stack overflow.

It also matches a byte that is not UTF-8 with nothing but a pattern of bytes (`--no-unicode`, `(?-u)`). .NET decodes such a byte to U+FFFD,
which `.` matches.

A pattern can be hostile, above all through the MCP server, so what refuses it must be cheap. .NET does not have the size rg measures, and
compiling a pattern to measure it is the cost to avoid.

## Decision

**Structure.** `Snip.RustRegex.Structure` reads a pattern into its parts, simplified as rg was measured to simplify them: `a|\x00` is a
class, which may hold a NUL, and `ab|\x00` is a choice with a text that is refused. The refusals of a NUL and of what ends a line both use it.

**Size.** `RustCompiledSize` adds up what each part takes, forward and backward. The numbers were found by looking for the smallest
`--regex-size-limit` that rg takes for 231 patterns. The source of the regex crate was not read; its licence is not recorded. Nothing is
compiled until the size is known to be within the limit.

**Order.** As in rg: errors of syntax, then a NUL, then what ends a line, then the size. Depth is checked as soon as the pattern is read.

**Text.** Bytes that are not UTF-8 are decoded to U+FFFF, which Unicode keeps out of texts, one for one where .NET put U+FFFD, so byte
offsets and counts stay the same (ADR-0340). The usual expression is used for all other text. For text with such bytes a second one is made
when first needed, in which `.`, negated classes, `\W`, `\D`, `\S` and `\P` leave U+FFFF out, and `\B` and `-w` do not match beside it.

## Consequences

Where the estimate and rg part ways:

- 180 of the 231 sizes are the same. Patterns of more than 10,000 bytes were within 0.6%, except that `\p{Greek}` and `\p{Lowercase}` count as all
  letters, and .NET refuses those names later. Small ones were up to 14% off, and `\AFoo\z` 28% (80 bytes).
- Classes come from .NET's Unicode tables, so sizes can move with a new .NET.
- Classes that hold more than 4 million ranges together are refused whatever the limit is: rg needs more than 100 MB for them.
- At a limit near 0, rg searches for short texts without its engine and takes them. That is imitated for up to 16 texts of at most 100 bytes,
  and for up to 250 or from 3,000 literals.
- A pattern both too deep and not valid gets the error of depth, where rg names the first error of syntax.

Bytes that are not UTF-8:

- With `(?-u)` anywhere in a pattern, all of it matches such bytes. rg does so only for the parts it holds for (BL-843).
- In a line that holds both such bytes and a U+FFFF of its own, nothing matches the U+FFFF.
- rg finds `\B` after a letter followed by a stray continuation byte, as in `a\x80b`; snip does not.

Also:

- `--binary`, `--no-binary`, `--text` and `--no-text` undo one another, as in rg, because the refusal of a NUL depends on the last one.
- `snip find` shares the reading of classes, so a character past U+FFFF in one, and classes nested very deep, no longer end it with an
  exception. It does not yet apply the regex crate's limits of size and depth to the rest (BL-842).

Measured on a computer busy with other work, start-up included; what it cost before is in brackets. All stayed below 160 MB:

| Pattern | Time |
|---|---|
| `\w{500}{5}` | 2.4 s |
| `((a{1000}){1000}){1000}`, `a{4000000000}` | 0.4 s |
| 100,000 nested groups | 1.9 s (8.6 s, and accepted) |
| 100,000 `*` | 1.4 s (22 s, and accepted) |
| 100,000 nested classes | 1.3 s (stack overflow) |
| 100,000 classes `[\w\s]` | 3.9 s |
| `-f` with 100,000 patterns such as `ab1\w+c` | 5.8 s (15 s, and accepted) |
| `-F` with a text of 4 million characters | 4.1 s (46 s and 1.5 GB) |

What rg accepts can still be slow: `-F -f` with a million words takes a minute (BL-844).
