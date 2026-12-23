# ADR-0311 — Snip.Csvkit.Sql holds a file's triggers, and refuses a write to their table as the statement runs

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-739)

## Context

ADR-0299 kept a file's triggers beside the session, which did not know of them. `DROP TRIGGER IF EXISTS r` said nothing and did
nothing, a write to a table with a trigger was refused only when the file was saved, or not at all when it left the same rows,
and a write that was rolled back kept a later change from being saved. "Observed" is the sqlite3 3.50.4 shell.

## Decision

- **The catalogue holds triggers** as it holds views: `SqlTrigger` (schema, name, the table or view it is on, its text),
  listed on `SqlTableOrView.Triggers` and in `MainObjects`, so `sqlite_schema` shows them, `SessionContents` sees a DROP TRIGGER as a change,
  the writer writes them, and a rollback brings them back. `SqliteKeptObjects` keeps the statistics alone. BL-747, which will
  run triggers, adds what it parses of the text to `SqlTrigger`.
- **A statement with a row to write to a table with a trigger fails before the first one**, with `cannot write to table t: Snip
  does not run its trigger r`. The trigger's event, `UPDATE OF` columns and WHEN clause are not looked at, as in ADR-0299: that needs
  a parser of CREATE TRIGGER, which comes with BL-747, and refusing too much loses nothing. Observed: a BEFORE INSERT trigger runs
  even for a row that `OR IGNORE` or `ON CONFLICT DO NOTHING` then skips, so such an INSERT is refused too. A statement with no row runs none
  (observed) and is not refused. The refusal is an ordinary error: it undoes its statement and leaves the transaction open.
- **The check when a file is saved is gone.** No statement can have written to a table while it had a trigger.
- **A trigger that could not be loaded** (ADR-0299's `NotLoaded`) cannot be dropped: `cannot drop trigger r, which Snip could not
  load from the database file`, also with IF EXISTS. SQLite refuses the whole of such a file (observed for five kinds of damage).
- **Control characters are escaped** (`\u001B`) in the names these two messages and the `saving it would lose` message show: the names come from an untrusted file,
  the messages are Snip's own, and a terminal may show them.

## Consequences

- A DELETE from a table whose only trigger is for INSERT is refused, though SQLite would run nothing. BL-747 ends that.
- What was committed before a refused write is saved, as after any other error; before, the whole save was refused.
- A write to a view is still `cannot modify v because it is a view`, also when it has an INSTEAD OF trigger (BL-747).
- A write to a table whose trigger could not be loaded succeeds in the session, and the save is refused; one that leaves the same
  rows saves nothing and says nothing.
