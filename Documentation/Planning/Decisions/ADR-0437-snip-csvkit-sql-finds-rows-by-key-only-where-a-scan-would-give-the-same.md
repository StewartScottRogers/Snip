# ADR-0437 — Snip.Csvkit.Sql finds rows by key only where a scan would give the same

- **Status:** Accepted
- **Date:** 2026-12-25
- **Decided by:** Claude under Stewart's delegation (BL-955)

## Context

UPDATE, DELETE and SELECT evaluated WHERE for every row, about 3 microseconds each. A trigger that changes one row of another table by its
key thus took time in proportion to that table for each row that fired it: a hang on tables of ordinary size.

## Decision

- **A key only narrows the scan** (`SqlKeyLookup`). It gives the rows that WHERE can be true for, in scan order, and WHERE is still evaluated for
  each of them. So a lookup can go wrong in two ways only: by leaving out a row, or by leaving out an error.
- **No row is left out.** A key is the rowid, or a unique index whose terms are all stored columns, without a WHERE. Each term needs a
  condition `column = value`, joined to the rest by AND, whose collation is the index's and which does not convert the column. The
  value names nothing of the row. The index gives every row of a key, as a damaged database file can hold several.
- **No error is left out.** Conditions are evaluated from left to right up to the first that is false. Those before the key's must
  neither fail nor be seen to run: literals, parameters, columns that are not VIRTUAL, comparisons, arithmetic, CAST, BETWEEN and IN lists.
  For a unique index, which can lack a row for its NULL, and for a value that is NULL, those after it must be so too, as NULL does not end an AND.
- **Anything else is a scan**: functions, subqueries, COLLATE, `IS`, OR, row values, joins and UPDATE FROM.
- **The list of a table's rows is made when first read** (`SqlLazyRows`), as a SELECT by key of a table that changes in between needs none.

## Consequences

- The time of such a trigger no longer grows with the table it changes. A test counts the rows WHERE is evaluated for.
- SQLite's own search finds no row for `rowid = -9223372036854775808.0`, where its scan finds the smallest rowid. Snip gives what the scan gives.
- A random test compares lookup and scan, each seed a case that can be run again.
