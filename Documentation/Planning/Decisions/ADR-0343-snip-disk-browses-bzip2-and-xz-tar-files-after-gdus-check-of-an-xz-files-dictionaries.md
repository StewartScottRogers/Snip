# ADR-0343 — snip disk browses bzip2 and xz tar files, after gdu's check of an xz file's dictionaries

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-604)

## Context

ADR-0215 stopped a run with exit 2 when `--archive-browsing` met a `.tar.bz2`, `.tbz2`, `.tar.xz` or `.txz` file, as the decoders
were csvkit's. They are shared now (ADR-0234). gdu 6.0.0 reads these files a block at a time and stops at the end of the tar data. Before it
decompresses an xz file it goes through its structure from the end (`internal/xzcheck`) and refuses a dictionary of more than 64 MiB
in any block. The terminal UI's file viewer already had that check (ADR-0313).

## Decision

- **The tar reader and `ArchiveLimits` of ADR-0215 serve all kinds of tar file.** `CompressedStreams` only gives them the decompressed bytes,
  a segment at a time, so an entry's data is passed over and never held. Nothing is written to disk.
- **gdu's check is one class, `XzDictionaryCheck`**, moved from the viewer to `Snip.Gdu.Scanner`, which the viewer references.
- **The 64 MiB limit is also given to the decoder.** The check goes by the index, which may name other blocks than the file holds.
- **An archive that cannot be read stays a file**, as for the other kinds. `ArchiveNotYetReadableException` is gone, and with it the exit 2.

## Consequences

- Measured on Windows, peak working set: 34 MiB for a file of 1.6 kB asking for 4 GiB in its first or a later block, as for a file asking for
  4 KiB (35 MiB); 39 MiB for 2.3 kB of bzip2 that hold 3 GiB; about 520 MiB for 0.5 MB of xz that
  hold 3 GiB in 17 blocks, and as much in 48 (gdu: about 360 MiB for both). The shared decoder takes a new window for each block of up to 64 MiB, which
  the garbage collector lets go of later; BL-806 keeps one.
- A file that unpacks to far more than its size takes as long as unpacking it does, as in gdu: neither limits the time. Archives are
  read side by side, so the memory of several such files adds up.
- Of 3,528 whole, cut and altered files, snip and gdu differ on 8, all damaged. Five snip browses and gdu keeps as files: snip reads
  no further than the tar data goes, and its bzip2 decoder, like bzip2 itself, accepts a code table that Go refuses. Three gdu browses and snip
  keeps as files: the packed size of an xz chunk is wrong, which gdu does not refuse.
