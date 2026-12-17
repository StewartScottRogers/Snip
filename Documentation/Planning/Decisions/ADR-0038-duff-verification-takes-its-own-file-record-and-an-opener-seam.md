# ADR-0038 — duff's verification and report take their own file record and a file-opener seam

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-070)

## Context

`Snip.Duff.Verification` ports duff 0.5.2's thorough mode (`-t`, `compare_files` and
`compare_file_contents` in `src/dufffile.c`, `process_clusters` in `src/duffdriver.c`) and its
cluster report (`report_cluster`, `print_cluster_header`, `get_field_terminator`). duff has no
release binary, so the oracle is the 0.5.2 source (ADR-0032). `Snip.Duff.Grouping` (BL-069) was
being built at the same time and had no cluster type yet.

## Decision

- The library defines its own `DuffFile(Path, Size)` record rather than referencing Grouping;
  `snip duplicates`' command maps Grouping's candidates to it. Neither part then waits on the other.
- `ByteComparisonClusterSplitter` follows `process_clusters` exactly: each file not yet reported
  or invalid gathers every later equal file; sizes that differ are unequal, empty files are equal
  without opening; a file that cannot be opened or read is warned about
  (`duff: <path>: <message>`, not with `-q`) and dropped, and when the first file is dropped the
  scan moves on. duff's sample comparison and same-inode shortcut only avoid work and never change
  which files are identical, so they are left to the digest path and the command.
- Files are opened through a `Func<string, Stream>` seam. The warning prints the thrown
  exception's message; the command's opener supplies strerror's text, so the part stays
  free of the real disk and of platform error wording.
- The header expands as `print_cluster_header` does, in .NET chars: an unknown escape before a
  character that C's `isgraph` or `isspace` accepts in the C locale prints as written; before any
  other character (control characters, and any non-ASCII character as a whole) it prints nothing;
  a trailing `%` prints a newline and ends the header.

## Consequences

The report and splitter are unit tested with in-memory streams, each output text citing its
0.5.2 source line. Bytes of a non-ASCII character after `%` differ from duff, which drops only the
character's first UTF-8 byte; that case has no oracle binary to measure against.
