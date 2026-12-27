# ADR-0496 — snip find leaves out -E and --ignore-contain entries in its own visitor, and reads each --ignore-file once

- **Status:** Accepted
- **Date:** 2026-12-26
- **Decided by:** Claude under Stewart's delegation (BL-930)

## Context

fd gives `-E` to its walker as overrides, which outrank every ignore file, and checks `--ignore-contain` as it visits a directory.
`Snip.Walk` has neither, and a change to it reaches every command that walks. fd reads each `--ignore-file` once. `Snip.Ignore` reads an
explicit file again for every search root, and `snip find` once more to report it: a second opening of a named pipe whose writer has
gone waits for ever.

## Decision

- **`FdResultVisitor` answers `SkipContents`** for what `-E` matches, for a directory that holds an `--ignore-contain` entry, and for a
  result under `--prune`. `FdSearch` asks about the search roots, which the walk does not show. `Snip.Walk` is unchanged.
- **`snip find` reads each `--ignore-file` once** (`FdNamedFilesReadOnce`), as ripgrep's port does. The class is repeated, because one
  upstream does not reference another (ADR-0004) and the shared layers are kept stable.
- **A pipe without a writer is waited for**, as in fd and ADR-0383. A call through the MCP server that only waits is ended after 30
  seconds (ADR-0459). A device without an end is an error after 64 MiB.
- **Nothing here writes or starts anything**, so no option asks `SideEffectGate`; an MCP call may read any file (ADR-0213).

## Consequences

Good: no shared layer changes, and no pipe is opened twice. Bad: an entry that `-E` leaves out is still matched against the ignore files
first, which costs time but changes no result.
