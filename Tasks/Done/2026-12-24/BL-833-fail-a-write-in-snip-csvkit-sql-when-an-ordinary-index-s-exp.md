---
id: BL-833
title: Fail a write in Snip.Csvkit.Sql when an ordinary index's expression fails for the row
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Csvkit/Snip.Csvkit.Sql.UnitLibrary/Execution/Statements, Original/Csvkit/Snip.Csvkit.Sql.UnitTests/Execution/Statements]
requirement: none
created: 2026-12-24
completed: 2026-12-24
---
# BL-833 — Fail a write in Snip.Csvkit.Sql when an ordinary index's expression fails for the row

## Goal

An INSERT or UPDATE fails at once when a term or the WHERE of an ordinary (not UNIQUE) index fails for the row, as SQLite's does, and not when the database file is saved.

## Context

Found by BL-651, which made CREATE INDEX compute the keys of the rows there are. Observed from the sqlite3 3.50.4 shell: after `CREATE TABLE t(a); CREATE INDEX i ON t(abs(a));`, `INSERT INTO t VALUES(-9223372036854775807-1)` is `integer overflow` and the table stays empty. Here the INSERT succeeds, and `SqliteDatabaseFile.Save` then refuses the whole save with `cannot write index i: integer overflow`, so the file is unharmed but the statements after it are lost too. `SqlRowWriter` asks only the UNIQUE indexes for their keys. Measure in which order SQLite reports this error and a constraint's. In the same place: `date('now')` in an index or a CHECK is `non-deterministic use of date() in an index` in SQLite when a row reaches it; `ISqlEvaluationScope.DeterministicPlace` (ADR-0357) can say it.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Filed by BL-651.

Closed by BL-928 without building it, by the rule of ADR-0395: only an index on an expression that fails for a row shows it, and the database file is left unharmed. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Unit tests pin an INSERT, an UPDATE and an upsert that fail with the shell's error for an ordinary index's term and for its WHERE, and leave the table as it was.
- Unit tests pin `date('now')` in an index and in a CHECK as the shell answers it.
- Snip.Csvkit.Sql.UnitLibrary meets the quality gates in `Measure-CodeQuality.ps1`: 100% line and branch coverage, complexity at most 10, CRAP at most 30.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only an index on an expression that fails for a row shows it, and the database file is left unharmed.
