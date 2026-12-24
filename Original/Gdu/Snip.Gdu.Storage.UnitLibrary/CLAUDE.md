# Snip.Gdu.Storage.UnitLibrary

gdu's `--db` and `--read-from-storage` as an SQLite file: stores a scanned tree and loads it back. Part of the gdu port behind `snip disk`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Design (ADR-0205)

- `ScanDatabase` is the way in: `MissingError` and `Prepare` before the scan, then `StoreScan` or `Load`. Its errors are gdu's texts, measured.
- The database is what gdu's is to a reader, not byte for byte: either program reads what the other wrote. Page numbers, row ids and header counters may differ.
- What `StoreScan` returns is built from the rows it stored, so a `--db` run shows what `-r` will: children in name order, no link text, whole seconds.
- A name or path is stored as its bytes, UTF-8 or not, as gdu does (`PathBytes`, ADR-0297), and rows are ordered by them.
- A database is written beside its path and renamed over it. The scan first saves one marked `unfinished`.
- `DatabasePathCheck` tells what is at the path, by `lstat`, and whether it may be replaced. Ask it just before anything is replaced, not only at the
  start, and never open the path to find out what it is (ADR-0366).
- `ReplacementFile` (the new file, the last look and the renaming) and `RegularFileCheck` are shared with `-o`'s `GduOutputFile`.
- `GduSqliteDatabase` knows gdu's two tables. `Sqlite/` is the file format alone, from sqlite.org's `fileformat2.html`; no SQLite source is read. The reader skips index b-trees.
- The file is untrusted: every page is read at most once and every length is checked before use. `Load_AnyByteChanged_LoadsOrFails` replaces each byte of a small database: keep it green.
- After a change to the writer, check a database of some thousand files with a real SQLite's `PRAGMA integrity_check` and with the pinned gdu: only they read the index.

- In the terminal UI (ADR-0328), `StoreScan` with `isStopped` stores a scan its user can stop, `StoreChanges` writes a tree back after items of it were
  deleted, and `Close` ends the writing. `DatabaseFileWriter` is the only writer: after a deletion it leaves a file alone that another program changed.

BadgerDB (`--db x.badger`) is not ported; `GduUnportedOptions` answers it.

## Side effects

Everything that writes a file or starts a program asks `SideEffectGate` (`Snip.SideEffects`) first, because the MCP server refuses
both (ADR-0213).
