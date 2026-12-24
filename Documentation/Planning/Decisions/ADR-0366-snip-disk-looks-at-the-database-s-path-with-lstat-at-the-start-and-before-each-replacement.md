# ADR-0366 — snip disk looks at the database's path with lstat at the start and before each replacement

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-861; the `-o` export, BL-880)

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

## The export of `-o` (BL-880)

`-o FILE` had the same fault: a disk that filled up during the write lost the export that was there. The same two classes now serve both:
`ReplacementFile` is the new file beside the path with the look just before the renaming, and `RegularFileCheck` tells what is no regular file.

- **As gdu** (measured on Linux and Windows): links are followed and the file they lead to is replaced; a link that leads nowhere is replaced
  itself; a pipe, a socket and a device are written to, and not opened before there is an export; a directory is refused only then; the new
  file gets the old one's read, write and execute permissions and nothing else of it (no owner, time, extended attribute or second hard link), and one that replaces
  nothing is its owner's alone (0600). An interrupted run leaves the old file, and the temporary one beside it.
- **The temporary file is only ever created.** A name that is taken, also by a link, is left alone and another number tried, as Go does.
- **When no file can be made beside the target** (a closed directory, a name with no room for more) gdu empties it and writes in place, so a full
  disk loses it. Snip writes in place too, as the output must not differ, but first what needs more room, behind what the file holds. When that
  fails it is cut off again, and the file is as it was. Only a run killed within that write, or a disk that fails, can still damage it.
- **The content is flushed to the disk before the renaming**, so an error the system reports late does not cost the old file. gdu does not.
- **What another program puts at the path during the write stays** when it is no regular file: `writing output file: rename ...: it is not a regular file`,
  exit 1. gdu replaces it.
- **The database stays open during the export**, as in gdu: on Windows `--db x -o x` then fails with `Access is denied.` and keeps the database.
- **`/dev/stdout` is known by its link in `/proc/N/fd`**, as neither .NET nor the link's text says that anything is there.
- **Left:** under a limit on file sizes (`ulimit -f`) Linux ends .NET's process, for any snip command, where gdu prints `file too large`. The old
  file stays unless it was being written in place. On Windows, `-o C:` and `-o ::` word their error otherwise than gdu.
