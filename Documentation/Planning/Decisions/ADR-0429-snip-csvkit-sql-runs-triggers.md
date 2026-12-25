# ADR-0429 — Snip.Csvkit.Sql runs triggers

- **Status:** Accepted; replaces the refusal of ADR-0311, whose catalogue of triggers stays
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-747)

## Context

A database file's triggers were held and never run, so every write to their table was refused, and CREATE TRIGGER was a syntax error.
csvsql 2.2.0 inserts into a view with an INSTEAD OF trigger, and into a table with an audit trigger. "Observed" is the pinned sqlite3
3.50.4 shell; no SQLite source was read.

## Decision

- **CREATE TRIGGER parses into the tree and its text is parsed again when a write first asks for it** (`SqlTrigger.Definition`), so a trigger
  of a file and one made in the session are run by the same code.
- **A trigger that does not parse is never passed over.** Its text may use SQL that Snip does not know (a window function) or be no
  trigger at all. A write with a row then fails as in ADR-0311, whatever its event: `cannot write to table t: Snip does not run its trigger r`.
- **A trigger's statements run through the same INSERT, UPDATE and DELETE runs as any other**, so an UPDATE in a trigger is held only to the
  constraints of what it sets, as elsewhere. `SqlStatementContext` carries what differs: the row as OLD and NEW, the schema that names are
  looked up in, and the outer statement's `OR`, which overrides the trigger's own (observed).
- **`recursive_triggers` is off**, as in SQLite and CPython by default, and PRAGMA is not in the subset. A running trigger is not fired
  again, so only a chain of different triggers goes deep. **The limit is 100**, the pinned shell's `trigger_depth`, where `limits.html`
  gives 1000 as the default: the oracle is the shell, and nothing ordinary comes near either. The shell itself ends without a word
  on a chain of 700. Each level takes little stack, and the last still evaluates an expression nested 900 deep (tested).
- **RAISE travels as `SqlRaisedException`** to the trigger that holds it, which skips the row, or ends the statement as a constraint's
  conflict resolution does.
- **A view's rows are given to the runs as a table of no schema** (`SqlTable.IsViewRows`), which only INSTEAD OF triggers act on.
- **With triggers, an UPDATE works out each row's new values as it writes the row**, since the triggers of an earlier row may have changed
  it. A subquery that reads no column of the row runs once (observed). ADR-0436 does the same without triggers.

## Consequences

- An error in a trigger's names is found when the trigger runs, not when the statement is compiled: a write of no row, or one whose WHEN
  is false, succeeds here where SQLite reports it. The other differences are in the library's `Execution/README.md`.
- A statement of a trigger that names no key scans its table, as every statement here does, so an INSERT of many rows whose trigger
  updates a large table without its key is slow. One that names a key finds its rows by it (ADR-0437).
