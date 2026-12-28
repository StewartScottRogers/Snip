# ADR-0565 — snip disk reads gdu's badger database whole and writes it as the logs badger replays

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-580)

## Context

`gdu --db x.badger` keeps a scan in a BadgerDB directory: one protocol buffers record for each directory under its path, and
a record of the analysis under `\0analysis`. Snip takes no package, so it reads and writes badger 4.9.6's format itself.
badger is under the Apache License 2.0, confirmed from `LICENSE` at tag v4.9.6 (ADR-0003; no `NOTICE` file) before its source
was read. A database directory is input nobody vouches for.

## Decision

- **Reading.** The manifest, the tables it lists (FlatBuffers index, Snappy blocks, CRC-32C checksums), the `.mem` logs and
  the value logs. The newest version of each key counts. The readers are written by hand from the formats; no package.
- **Writing is append-only, and makes no table.** badger replays `.mem` logs when it opens a database and turns them into
  tables itself, so Snip writes new `.mem` files, a value over 1 MiB into a new value log, and a manifest that lists
  nothing. Nothing that is there is changed, and the analysis record is written last, so a run that is killed or a full disk
  leaves a database that says it is incomplete, or says what it said before.
- **A scan replaces the database, as in gdu.** Only regular files with badger's names are deleted, one by one, the manifest
  last, and only when the whole directory passes gdu's check. A database another program has open is left alone.
- **Hostile input is refused.** Every offset and length is checked, what is decoded is counted against what the files hold
  (64 MiB and 64 bytes a byte, at most 2 GiB), a record may not name `.`, `..`, a path or a name twice, and an encrypted or
  zstd-compressed table, which gdu never makes, is an error.
- **The run shows what it scanned**, as gdu's stored tree keeps link texts, fractions of a second and a directory's own usage.

## Known differences from gdu

- A damaged database, or one lacking a directory's record, is an error with Snip's own reason; gdu shows such a directory
  empty. Only the words about the manifest are badger's.
- Off Windows badger locks the directory with `flock`, which .NET does not offer: Snip goes by the process number badger
  writes into `LOCK`. A badger in another process namespace is not seen.
- Snip makes no `KEYREGISTRY` or `DISCARD`; badger makes both when it next opens the database.

## Consequences

- Through the MCP server a call may read a badger database but not create or replace one (ADR-0213).
- The tree is held in memory whole, where gdu reads each directory when it is needed.
- After `d` or `e` in the terminal UI the whole tree is written again, so the database grows until badger compacts it.
