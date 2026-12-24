# ADR-0363 — snip disk writes a listing while it makes it, 16 thousand characters at a time

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-670)

## Context

`--depth` prints every item's whole path, as gdu does, so a listing can be far longer than its tree: the paths of directories inside
each other add up to the square of their number. ADR-0261 stopped keeping those paths in the tree, but the listing still held them all,
and then the whole text. An export of 160 KB with 9,997 directories inside each other took 727 MB for its 100 million characters.
With names of ten letters it passed 2 GB. The MCP server took as much, though it returns 500,000 characters at most (ADR-0348).

## Decision

- **The entries of a listing are made when they are asked for**, and so are its lines. An item's path is joined from the names above it
  for its own line and then dropped. This holds for every kind of listing, so there is one way through the code. `--top` still reads the
  whole tree first, because the largest file can be the last.
- **Lines are held until they come to 16,384 characters, then written together, always up to the end of a line.** A write for each line
  would be a call to the system for each. The console host's writer passes text on in pieces of about 1,000 characters anyway, so a larger
  block would save nothing.
- **Cancelling is looked at before each line.** What is held then is not written.
- **Errors keep their place.** All that can fail (the scan, the import, the database, the options) is over before the first
  line is made, so no error comes after part of a listing that came before it until now. Only writing can fail later, and it could before.

## Consequences

- Measured on Windows (Release build, best of four alternated runs, highest working set): the export above 727 MB before, 67 MB after, in the
  same time. The same export with names of ten letters, 550 million characters, takes 67 MB. A listing of 100,000 real files to any depth
  went from 126 MB to 101 MB, in the same time.
- A call through the MCP server for the export above stops at its limit after 67 MB instead of 729 MB.
- A reader that goes away (`| head -1`) or a passed output limit ends the listing, not only the writing of it.
- The tree itself is still held whole, and so is the list of the items of each directory being listed.
