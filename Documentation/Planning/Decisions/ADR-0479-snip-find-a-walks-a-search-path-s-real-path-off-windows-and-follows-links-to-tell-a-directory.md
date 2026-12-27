# ADR-0479 — snip find -a walks a search path's real path off Windows, and follows links to tell a directory

- **Status:** Accepted
- **Date:** 2026-12-26
- **Decided by:** Claude under Stewart's delegation (BL-787)

## Context

Measured on fd 10.5.2:

- Linux: `-a` resolves every link in the search path, so a link to `dir`, a chain of links, `./link/.` and `link-into-dir/..` all print
  results below the real `dir`. A link to nothing, a loop, a link to a file, `a-file/..` and `missing/..` are refused.
- Windows: `-a` keeps a junction as typed. A junction to nothing, to itself or to such a junction is refused. `a-file\..` and `missing\..` are
  accepted, because Windows drops `..` from the text.

.NET's `Directory.Exists` differs from both: on Windows it says yes for a junction to nothing, and elsewhere it drops `..` before it asks.

## Decision

- **Whether a search path is a directory** is asked of `stat` on Linux and macOS, on the path's own bytes (ADR-0454). On Windows it is
  `Directory.Exists`, and for a reparse point also whether `ResolveLinkTarget` ends at a directory.
- **The root of `-a`** is `realpath` of the search path on Linux and macOS, and Windows' own reading of the text on Windows.
- macOS is not measured; it follows `realpath` and `stat`, which Rust calls too.

## Consequences

Good: `-a` prints fd's paths, and a broken link is an error with exit code 1. Bad: a Windows reparse point costs one more open per search root.
