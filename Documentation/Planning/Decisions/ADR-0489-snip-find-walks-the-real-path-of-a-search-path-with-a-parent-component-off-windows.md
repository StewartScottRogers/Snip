# ADR-0489 — snip find walks the real path of a search path with `..` off Windows, and shows it as given

- **Status:** Accepted
- **Date:** 2026-12-26
- **Decided by:** Claude under Stewart's delegation (BL-978)

## Context

Measured on fd 10.5.2 on Linux, with `labs` a link to `dir/sub`: `fd . labs/..` lists what is in `dir` and writes each result as
`labs/../name`, so `-x` reaches those files. .NET drops `..` from a path's text before it opens it, so the walk listed the folder that
holds `labs` and `-x` ran on other files.

## Decision

Off Windows, a search path with a `..` component is walked from its `realpath`, and every path the walk gives back is written below
the search path as given (`FdWalkedRoot`). Each search path is walked on its own, one after the other, as the walk did before.
Windows drops `..` from the text itself, so nothing changes there.

## Consequences

- Results, errors, `-p` and `-x` use the path as given; what is read from the disk uses the real path.
- The shared walk still drops `..`, so a port that walks a given path has to do this, or the walk has to change.
- macOS is not measured; it follows `realpath`.
