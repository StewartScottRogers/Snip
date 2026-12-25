# ADR-0297: snip disk reads names by their bytes on Linux and macOS

- Status: Accepted
- Date: 2026-12-23
- Decided by Claude under Stewart's delegation (BL-731)

## Context

A name on Linux is any bytes but `/` and NUL. .NET turns a byte that is not UTF-8 into U+FFFD, and turns that back into the
three bytes `EF BF BD`, which name another file or none. So `snip disk` could not find a file named `bad` + `FF` again after
listing it, and the exception dropped its whole directory from the listing and from every total. The same happened when a file
was deleted while its directory was read, or when a directory could be listed but not searched.

gdu 6.0.0 opens each directory once, reads its entries, and describes them with `fstatat` through that descriptor (its MIT
source was read). Measured with the pinned Linux build:

| Case | gdu |
|---|---|
| names `x` + `FF`, `x` + `FE` and `x` + `EF BF BD` | three entries, ordered by their bytes; a listing writes the bytes as they are, an export U+FFFD for each byte |
| a file it may not describe | `gdu: cannot access '<path>': Permission denied`, its directory flagged `!`, the rest listed |
| a directory it may not read | `gdu: cannot read directory '<path>': Permission denied`, without Go's `open <path>:` (on Windows too) |
| a pipe, a socket | flagged as a file, and `@` |

## Decision

- `PathBytes` holds a path as text: a byte outside valid UTF-8 is the lone surrogate 0xDC00 above it, as in ADR-0242. Two names
  of different bytes are never the same text, the text gives back its bytes, and its order is the order of the bytes.
- `Unix/LibcDirectoryReader` lists directories, reads links and opens such an archive through the .NET runtime's own wrappers
  (`SystemNative_OpenDir`, `ReadDir`, `CloseDir`, `ReadLink`, `Open`), as ADR-0014 does for `stat`: one layout for every Unix. Entries are
  described with `fstatat` from the open directory, as gdu does, so the names and the sizes are always of the same directory.
- An entry that cannot be described no longer costs its directory: it is reported as gdu does. Entries read before a directory
  fails are kept.
- **What .NET opens or deletes by name is never such a name.** The terminal UI refuses to delete or empty an item when any part of its path is such a name (off Windows): .NET
  would act on the file named with U+FFFD beside it. BL-746 is to do it by bytes. The `--db` database holds the bytes, as gdu's does.

Turning the bytes into U+FFFD and looking a file up some other way was rejected: names would no longer be distinct, and the wrong
file could be read or deleted.

## Consequences

- snip writes U+FFFD for each byte that is not UTF-8 in a listing, and on standard error, where gdu writes the byte (BL-744). An export
  is the same as gdu's.
- A root or a pattern given on the command line with such a byte still reaches snip as U+FFFD, so it is not found (BL-745). ADR-0423 changed this for roots and `-i`.
- Where ADR-0142 finds no `lstat` (musl, a processor it does not know) directories are still read through `System.IO`, with the old fault.
- A directory deleted while it is being read ends there without an error: the C library's `readdir` hides what gdu's own call reports.
- macOS's APFS refuses a name that is not UTF-8, so there only a disk of another kind can hold one. macOS was not measured.
