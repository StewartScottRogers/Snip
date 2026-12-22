# ADR-0178 — Snip.Csvkit.Sql counts expression depth as SQLite does, and parses and runs on a deep stack

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-457)

## Context

The parser and the evaluator recurse once per level of an expression, a subquery or a FROM clause. About 420 nested
parentheses overflowed the 1 MB stack of a Windows main thread in a Debug build, and a stack overflow ends the process:
no `catch` sees it. SQLite refuses an expression tree deeper than 1000 (`limits.html`), but what it counts is
not documented: parentheses, unary `+`, COLLATE and subqueries in FROM add nothing, and the sqlite3 3.50.4 shell took ten
million nested parentheses. The shell itself crashes on some nesting (a subquery in FROM 3000 deep).

## Decision

- **SQLite's limit, counted as observed.** `SqlNestingLimits` measures each node as it is parsed and refuses a tree past
  1000 with `Expression tree is too large (maximum depth 1000)`. The heights of the expressions that enclose a subquery
  count towards it, which is why scalar subqueries nest 43 deep. The tests hold the longest nesting the shell takes, and
  one more, for each kind of node.
- **A limit of our own on everything else**: 2500 levels of any kind, open at once in the parser or building on one another
  in the tree (joins, compound operators and common table expressions included), then `parser stack overflow`, the
  words SQLite's change log gives its own parser's old limit. A join of more than 200 terms is SQLite's
  `too many FROM clause terms, max: 200`.
- **A 128 MB stack.** Every entry that parses text or runs a statement goes through `SqlDeepStack`, which runs it on a
  thread of its own and waits. The deepest nesting allowed was measured to fit 32 MB in a Debug build. The size is address
  space; memory is used only as deep as a statement recurses.

Rejected: checking the remaining stack at each recursion, which cannot reach the compiler-written equality of the syntax
tree's records or nested LINQ iterators; and a lower limit that fits 1 MB, which would refuse SQL that SQLite runs.

## Consequences

- Text SQLite takes and Snip refuses: more than 2500 nested parentheses, unary `+`, COLLATE or FROM levels; and a tree past
  1000 only because of `x AND 0` or `x IN ()`, which SQLite reduces to a constant as it parses.
- NOT, calls or CASE nested past 2500 are `parser stack overflow`, where SQLite says the tree is too large.
- A subquery's depth is refused as it is parsed. SQLite does so as it resolves names, so when a statement has both faults
  it can report the missing table or a later syntax error instead.
- `SqlExpressionEvaluator.Evaluate` runs on its caller's stack; only the session and the select executor move to a deep one.
- `Snip.Csvkit.Sqlite`'s `SqlNesting` guard (ADR-0172) no longer prevents a crash. It still refuses schema text nested
  past 400 tokens, which SQLite would accept.
