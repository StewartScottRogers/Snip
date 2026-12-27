# ADR-0494 — snip search resolves a path up to its last `..` off Windows, and shows it as given

- **Status:** Accepted
- **Date:** 2026-12-26
- **Decided by:** Claude under Stewart's delegation (BL-980)

## Context

Measured on rg 16.0.0 on Linux, with `labs` a link to `dir/sub`: `rg needle labs/..` searches `dir` and prints `labs/../name`;
`labs/../file` is the file in `dir`, also for `--pre`, `-z`, `-f` and `--ignore-file`; `missing/..` and `file/..` are errors.
Ignore rules of the folders above are those of the folder reached, and `-g` and anchored `--ignore-file` patterns match the path as
given. .NET drops `..` from a path's text before it opens it, so snip searched other files.

## Decision

Off Windows, what a path names up to its last `..` is resolved with `realpath` and the rest is kept (`ParentResolvedPath`).
`RipgrepPathFiles` does this wherever it opens or asks about a path. A searched path of this kind is walked by itself from the
resolved path, and every path the walk gives back is written below the path as given (`SearchRoot`).
`IgnoreDirectory.OpenRoot` takes the folder to read apart from the path its patterns are matched against.

## Consequences

- Results and messages use the path as given; what is read from the disk uses the resolved path.
- On several threads such a path is walked after the others rather than with them; their order was never fixed.
- `snip find` resolves the whole path instead (ADR-0489).
- macOS's `realpath` answers for `file/..` with the folder that holds the file, so `stat` is asked first and no real path is given
  where it refuses (BL-981). rg is not measured on macOS; `stat` is the kernel's own lookup, as opening the path is.
- Windows drops `..` from the text itself, so nothing changes there.
