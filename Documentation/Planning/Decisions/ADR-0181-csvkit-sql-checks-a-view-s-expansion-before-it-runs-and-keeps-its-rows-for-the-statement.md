# ADR-0181 — Snip.Csvkit.Sql checks a view's expansion before it runs it, and keeps its rows for the statement

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-459)

## Context

csvkit queries views, so the Sql library must run CREATE VIEW and the reader must load a file's views. A view's text may
come from an untrusted file. A view can read itself, nest as deep as there are views, or read the view before it twice, so
that thirty short views stand for a billion reads. SQLite puts each view's SELECT in place of its name before it runs
anything. Its documentation does not say what ends that; the errors were observed from the sqlite3 3.50.4 shell.

## Decision

- **A view is checked whole before it runs** (`SqlViewExpansion`). When a SELECT is parsed for CREATE VIEW, the tables it
  reads are listed with the height of the expressions around each. From those lists alone, in time that grows with the
  lists and not with the expansion, a view ends in SQLite's error when it reads itself (`view v is circularly defined`),
  when the expressions around and in the views pass 1000 (`Expression tree is too large (maximum depth 1000)`), or when a
  table or view would be read more than 65535 times (`too many references to "t": max 65535`).
- **The 2500 levels of ADR-0178 hold through views too**, so running them fits its stack. More than 1250 views, each in the FROM of
  the next, are `parser stack overflow`; the shell answers 1591 and crashes on 1592.
- **A view's rows are kept until the catalogue changes**, within one statement. Views that share a view run it once.
- **A file's view is loaded only when its row holds exactly the text SQLite stores**: `CREATE VIEW `, then the definition
  of a view of the row's name. Loading runs no SELECT. Any other view, or one outside the library's subset, stays in
  `NotLoaded`: unlike a table's, its absence loses no rows, and the caller is told.
- **A loaded view is written back with that text, letter for letter.** A file with a view in `NotLoaded` is still refused
  on saving (ADR-0174). So no save loses a view. This changes what ADR-0172 and ADR-0174 say of views, and nothing else in them.

Rejected: running views without the check and stopping at a depth, which leaves the doubling chain running for hours; and
rebuilding a view's text from its tree, which would lose its comments and spacing.

## Consequences

- The rows a view gives are held in memory and are not bounded: a chain of joins under the 65535 limit can still
  multiply rows, as it can in SQLite. The shell did not finish such chains of 14 and 15 views in the time allowed.
- The expressions and references of the statement that reads the views are not added to theirs, so the limits are reached
  slightly later than in SQLite: a scalar subquery around the chain takes one view more.
- Kept rows make a view with `random()` give the same row to two subqueries of one statement; in SQLite they differ.
- SQLite's `at most 64 tables in a join`, which it also applies to views it merges into a join, is not raised (BL-489).
