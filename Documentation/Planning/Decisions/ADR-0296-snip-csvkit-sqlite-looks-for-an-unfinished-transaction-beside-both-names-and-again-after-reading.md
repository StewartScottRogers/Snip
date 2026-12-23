# ADR-0296 — Snip.Csvkit.Sqlite looks for an unfinished transaction beside both names of a database, and again after reading

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-460)

## Context

ADR-0174 refuses a database with a rollback journal or write-ahead log beside it, looked for once, beside the file a symbolic
link leads to. "Observed" below is the sqlite3 3.50.4 shell on Windows, or the 3.46.1 library on Linux, on a database
copied in the middle of a transaction with its real journal. `howtocorrupt.html` 2.6 says the unix interface resolves links
and says nothing of Windows. Observed: on Windows SQLite uses a journal beside the **link** and ignores one beside the target;
on Linux it is the other way round. Observed on Linux: SQLite waits for ever when the journal is a named pipe.

## Decision

- **Both names, on every platform.** The files are looked for beside the path as given and beside the file it leads to.
- **Looked for again after reading**, and the file's contents are compared with those first read. A transaction that began
  meanwhile has left a file; one that also ended has changed the contents.
- **A pipe, or a device without a length, is refused at once** with `unable to open database file`, whether it is the
  database, the journal or the log. So are a folder and a file that may not be read.
- **Still stricter than SQLite, as ADR-0174 chose.** Observed: SQLite ignores, and deletes, a journal with the wrong magic, cut
  short or with a page count of zero, one beside an empty database, and a log that is only a header. By
  `atomiccommit.html` 4.2 a journal that names a super-journal which is gone is not hot. Snip refuses them all, since it
  never deletes one, and SQLite would act on it later.

## Consequences

- Snip never creates, changes or deletes a journal, a log or a shared-memory file.
- Opening reads the file once more.
- Not found: a journal named after another link in a chain, after a hard link, or in the 8.3 form (`.nal`) that a specially
  built SQLite uses; and a crash under `journal_mode` OFF or MEMORY, which leaves no file.
- A transaction that begins after the last look does not affect what was read. When Snip saves, it looks again just before
  the rename; between that and the rename another program's commit can still be lost (ADR-0174).
