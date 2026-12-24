# ADR-0328 — snip disk keeps its database in step with the terminal UI, and deletes only what is still as stored

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-581)

## Context

ADR-0205 stored scans in gdu's SQLite database outside the terminal UI. In the UI, deleting, emptying and rescanning must change
the database too. Measured with gdu 6.0.0 in a Windows pseudo-terminal, on trees made for it:

- `d` and `e` change the item's rows and the totals of every directory above. An emptied file is stored with the zero time.
- `r` in a subdirectory scans the whole root and lists its top. With `-r` it replaces the database.
- A scan the user stops is stored as `stopped`, and `-r` lists it.
- A database that cannot be loaded is one `Error: reading stored analysis: ...` line and exit 1 before the UI starts.
- With `-r`, `d` on an item stored as a file that is a directory by now deletes that directory with everything in it.
- With the database read-only, `d` deletes on the disk, leaves the item listed and says nothing.

A stored listing can be months old, and the file may come from someone else.

## Decision

- **The database follows gdu**, in everything measured above but the last two. After the same deletion and the same emptying, gdu and
  snip leave the same rows but for their ids, and each lists what the other left.
- **A listing from `-r` deletes only what is still as stored**, on purpose unlike gdu. Until `r` scans again, an item is deleted or
  emptied only when it and everything below it has the stored kind, size and time in seconds, and nothing was added. It is looked at just
  before it is changed. An item that is gone already leaves the listing, as in gdu. Emptying a directory
  looks at each stored item in it, and leaves what was added beside them.
- **Nothing is deleted through a link.** ADR-0204 holds: a link is deleted itself, and one above the item refuses it. In a listing
  from `-r` a scanned root that is a link refuses too, because the database does not tell where it led.
- **A name that leads elsewhere is refused.** ADR-0204 refuses `..` and separators. In a listing from `-r` on Windows so is a name with
  a colon, or a last dot or space, which Windows can take for another file's.
- **The whole database is written again** beside the old one and renamed over it, as after a scan. It is left alone when it is not
  what this run last read or wrote, cannot be opened for writing, or has another program's unfinished change beside it. The user is then
  told that it still lists what is gone.
- **Quitting loses nothing that was done.** What is deleted by the time the UI ends leaves the database. A scan that still runs
  is not stored: the database says that it is incomplete.

## Known differences from gdu

- Triggers, views and other indexes in the database are dropped when it is written again, and never run.
- gdu keeps the inode of an emptied hard link in its row (read from its source, not measured). Snip does not.
- A junction listed by `-r` is not deleted until `r`: its row does not tell it from an empty file.

## Consequences

- Deleting a large stored directory first reads it on the disk once more.
- Between that look and the deletion another program can still change the item.
- Through the MCP server neither the disk nor the database is changed (ADR-0213).
