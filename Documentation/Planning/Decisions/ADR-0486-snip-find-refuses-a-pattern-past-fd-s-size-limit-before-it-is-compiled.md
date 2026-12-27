# ADR-0486: snip find refuses a pattern past fd's size limit before it is compiled

- **Status:** Accepted
- **Date:** 2026-12-26
- **Decided by:** Claude under Stewart's delegation (BL-842)

## Context

fd 10.5.2 compiles no pattern that takes more than the regex crate's default limit of 10485760 bytes. `snip find` compiled such patterns with .NET,
which costs a hostile pattern's time and memory, also through the MCP server. ADR-0352 gave `snip search` a way to work out the crate's size from a
pattern's parts.

fd was measured by the largest count it takes of each of 40 patterns, with `-i` and `-s`. With the flags fd reads a pattern with (case as `-i`, `-s`
or smart case says, `.` matching a line feed, Unicode), ADR-0352's estimate is within 0.5% of fd, with one exception: a capture group takes nothing
in fd, where the estimate, made for ripgrep, gives it two states. `(a){327675}` is taken by fd just as `a{327675}` is.

## Decision

- **`NamePattern` refuses a regular expression past the limit** after its syntax and its depth (ADR-0373), and before .NET compiles anything. It holds
  for every pattern, those of `--and`, and for a fixed or exact string that ignores case. `--exclude` and `-g` patterns are globs and are not measured.
- **A pattern past the limit is not given to .NET at all.** The syntax errors `RustRegexTranslator` finds still come before the size. Those only
  .NET finds (an unbalanced group, a property that does not exist) are not looked for: such a pattern, also past the limit, gets the size refusal.
- **`RustCompiledSize.Exceeds` can leave captures out** (`countsCaptures: false`), which `snip find` asks for. `snip search` counts them as before.
- **`LeadingDotPattern` still looks at a pattern that is too large**, since fd reads its parts and does not compile it to do so.

## Consequences

- A refused pattern gives fd's text and exit code 1, and takes no time or memory that grows with what it repeats.
- The size is an estimate. A pattern within a few parts of the limit, as `\w{210}`, can be refused by one and taken by the other.
