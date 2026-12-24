# ADR-0366 — snip disk looks at the database's path with lstat at the start and before each replacement

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-861)

## Context

`snip disk --db p` with `p` a named pipe or a socket put a database in its place, also with `-r` and `-f`, and it was lost. The check
at the start read `System.IO`, which calls both a regular file. Measured on Linux as an ordinary user, gdu 6.0.0 refuses a pipe, a
socket, a directory and every link, whatever it leads to, with `it is not a regular file` and exit 1, and changes nothing. On
Windows it answers so for `NUL`, which `System.IO` says is not there.

gdu writes into the file it opened after its check. Snip writes a new file and renames it over the path (ADR-0205), at the start of a
scan and at its end. So whatever another program put at the path during a scan, which can take hours, was replaced.

## Decision

- **`lstat` decides**, through the same reader as the scan (ADR-0142). A link is not followed, and nothing but a regular file is opened.
- **The same check runs just before each renaming.** A database of gdu's, an empty file or nothing may be replaced, as at the start.
  Anything else stays, the new file is removed, and the scan is shown all the same, as for any database that cannot be written.
- **The rule is what is there, not whether it is the same file.** File systems exist whose inode numbers or times change by
  themselves; a comparison would then drop a finished scan without a word.
- **A deletion in the terminal UI looks before it opens** the database for writing, as opening a pipe waits for its other end.
- **Without `lstat`** (musl, an unknown processor) an empty file is refused too, as a pipe cannot be told from it.
- **The mode is changed before a removal on Windows only.** Elsewhere the change is not needed and would go through a link.

## Known differences from gdu

- Between the last look and the renaming lies a moment in which another program can still put something there, and lose it. The base
  class library has no renaming that asks for a certain file to be replaced.
- When a directory above the path is closed to the user, gdu says `checking the database: lstat ...: permission denied`, and Snip
  `creating sqlite analyzer: unable to open database file (14)`. Both exit with 1.

## Consequences

- A database another gdu or snip wrote at the path during the scan is replaced by the one that ends last, as before.
- Through the MCP server nothing is written (ADR-0213); the gate is asked before the database is removed or written.
