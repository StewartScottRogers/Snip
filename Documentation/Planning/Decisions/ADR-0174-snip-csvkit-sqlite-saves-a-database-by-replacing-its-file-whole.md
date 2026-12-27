# ADR-0174 — Snip.Csvkit.Sqlite saves a database by replacing its file whole

- **Status:** Accepted
- **Date:** 2026-12-21
- **Decided by:** Claude under Stewart's delegation (BL-325)

## Context

`csvsql --db sqlite:///file.db --insert` changes a database file that belongs to the user, so the worst outcome is lost
data. SQLite changes pages in place under a journal. Snip holds the whole database in a `SqlSession` (ADR-0172) and has no
journal, so it writes a whole new file. A session does not hold everything a file can.

## Decision

- **A new file, then one rename.** `SqliteDatabaseFile.Save` writes a file with a unique name beside the database, flushes
  it to the disk and renames it over the database. On any failure the database is byte for byte what it was, and only that
  new file is deleted. The new file takes the old one's permissions first (Windows access list, or Unix mode), so its
  contents are never more widely readable. A symbolic link is followed; the file it leads to is replaced.
- **Refused before anything is written**, with a message:
  - a file with views, triggers or `sqlite_stat` tables (`NotLoaded`). Keeping their text would not be enough: the session
    does not fire triggers, so rows it added would lack what they do;
  - a file another program has changed since it was read (SHA-256 of the whole file);
  - a rollback journal beside it whose header is not zero, or a `-wal` file that is not empty, even when the database
    itself is missing, since SQLite would apply it to the new file. SQLite calls a journal hot under narrower rules;
    refusing more is safe.

  The last two are checked again just before the rename.
- **What the reader would refuse is not written**: more than 2,000 columns, expressions nested past `SqlNesting`, text that
  is not valid Unicode, a record over 1,000,000,000 bytes.
- **Header fields.** `fileformat2.html` 1.3:

| Field | New file | Rewritten file |
|---|---|---|
| page size, reserved bytes | 4096, 0 | kept; the reserved bytes are zero |
| text encoding | 1 (UTF-8) | kept, UTF-16 included; 0 (no tables yet) becomes 1 |
| `user_version`, `application_id`, default cache size | 0 | kept |
| change counter, schema cookie | 1 | one more than before, so open connections read the file again |
| schema format | 4 | 4, as the session's DESC indexes and integers 0 and 1 are written so |
| auto-vacuum, incremental vacuum | 0 | kept (BL-474): pointer-map pages are written, every root page comes before every other page, and offset 52 holds the largest root page, 1 with no tables (`fileformat2.html` 1.8) |
| SQLite version | 3050004 | 3050004, the version whose behaviour Snip follows |

- **A UTF-16 file's indexes are sorted again.** SQLite compares BINARY text by its bytes in the file's encoding, and NOCASE
  and RTRIM by UTF-8 (observed), while the session orders by UTF-8. `SqlSchemaIndex.Terms` says what each term sorts by.

## Consequences

- 308 databases made by the sqlite3 3.50.4 shell were each saved, changed and saved again: `PRAGMA integrity_check` was `ok` for
  each, and the dump with rowids equal to what the shell's own change gave. They covered page sizes 512 to 65536, the
  three encodings, reserved bytes, overflow, empty tables and every storage class. A 1.1 GB file, past the lock-byte page, was `ok` too. Nothing is
  committed.
- On Windows a save fails while another program has the file open for writing. On Linux and macOS nothing tells: a
  connection that stays open goes on with the old file, and what it writes later is lost. Between the last check and the
  rename there is a moment in which another program's commit would be lost, on every platform.
- A file's owner, hard links, alternate streams and creation time are not carried over. After a power failure on Linux or
  macOS the directory may still name the old file, which is whole.
- A rewrite leaves no free pages, as VACUUM does.
- Since BL-459 (ADR-0182) a view the session holds is written back with its exact text. Only one it could not load is
  refused.
- Since BL-473 (ADR-0299) triggers and `sqlite_stat` tables are written back too. Refused are a table with a trigger that was
  written to, and any of these that is damaged.
