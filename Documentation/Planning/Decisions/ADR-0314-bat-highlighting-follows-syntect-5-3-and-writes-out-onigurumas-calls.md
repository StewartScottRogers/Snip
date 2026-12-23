# ADR-0314: bat's highlighting follows syntect 5.3.0, and Oniguruma's subexpression calls are written out

- Status: Accepted
- Date: 2026-12-23
- Decided by Claude under Stewart's delegation (BL-529)
- Changes: ADR-0051 (patterns), ADR-0062 (`pop: N`, the start contexts, back-references) and ADR-0190 (patterns that never match)

## Context

`snip view -f` differed from bat 0.27.0 on 28 of 251 files of bat's own syntax test sources, 14 of them through a syntax
with no licence. ADR-0062 translated syntect 5.2.0's parser; bat 0.27.0's `Cargo.lock` pins 5.3.0 (MIT, the same licence
file). Reading both beside Snip's code showed what the first translation missed.

## Decision

Snip does what syntect 5.3.0 does, also where Sublime Text differs:

- **Every `pop` pops one context**, whatever its value: `pop: 2` and `pop: false` too. ADR-0062 popped N; the Julia syntax uses such counts.
- **A capture group inside a lookahead or lookbehind gives no scope**, and named groups are not counted.
- **Only a pop's back-references name the captures of the match that pushed the context.** In any other pattern `\1` is the pattern's own
  group. A context that includes such a pop keeps the captures too.
- **The syntax's scope sits on the start context**, so it stays when `main` is popped or set; `main` carries it for a push from
  any syntax.
- **A pop that would loop gives way** to a later pattern matching at the same place.
- **No push past 100 contexts.** The line ends there unmarked and the next line starts in the same context (5.3.0 added this).
- **`[:alpha:]` is `\p{L}` and `[:alnum:]` is `\p{L}\p{N}`**, as syntect rewrites them.

Patterns:

- **`^` does not match at the end of a text that ends in a line break**, as in Oniguruma; .NET's does.
- **A subexpression call becomes a copy of the group it names**, capturing into the same number. A group that calls itself is
  copied 19 levels deep: bat was measured to match 20 nested parentheses with the JavaScript syntax's recursive pattern and not 21, with
  the rest of the line still searched. This replaces ADR-0190's balancing group, which had no limit and took quadratic time. A pattern that
  would pass 64 KiB is copied less deep.
- `\p{Print}` and `\p{Graph}`, a quantifier after a quantifier, and a backslash before a letter with no meaning are translated. Every pattern
  of every bundled syntax now compiles, which a unit test checks.

Two limits are Snip's own, for text or definitions that would otherwise never finish:

- One search gives up after 5 seconds and counts as no match. Oniguruma gives up after a number of retries, which .NET cannot count.
- After 1,000 matches in a row that consume nothing, the parse goes on past the next character. syntect would run for ever.

## Consequences

Measured with `-f --style=plain --theme=Dracula` and `COLORTERM=truecolor`: 236 of the 251 files print bat's bytes. The other 15 need a
syntax with no licence: 14 are in one, and `SLS/test.sls` holds Jinja2 inside YAML. A line of 16,000 opening parentheses in JavaScript,
which took more than 200 seconds, takes about one.

.NET matches UTF-16 code units, so `.` or a negated class takes half of a character past U+FFFF: an emoji in a Rust character literal is still coloured
differently (BL-754).
