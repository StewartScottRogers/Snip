# ADR-0054 — eza's --git status is computed by hand from HEAD, the index and the working tree, and directories take a measured rank

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-102)

## Context

`snip list --git` must print eza 0.23.5's two-character status (staged, then unstaged) for each
entry, and for each directory the status eza aggregates from the files under it. eza is EUPL-1.2,
so its source is never read (ADR-0003); the behaviour below was measured from the pinned
`eza.exe` (Windows x64, `[+git]`) on repositories git built in a temporary directory. Snip may use
neither a git library nor a git child process.

## Decision

- `Snip.Eza.Git.UnitLibrary/Status` computes the status from the objects `Snip.Eza.Git` already
  reads: the staged column compares HEAD's flattened tree with the index's stage 0 entries
  (absent in HEAD: N; absent in the index: D; file type differs: T; mode or blob differs: M); the
  unstaged column compares the index with the working tree (missing: D; size and modification time
  equal to the index's: unchanged; otherwise the bytes are hashed as a blob, no line ending
  filter). Renames are not detected, as eza does not detect them. A path with index stages 1 to 3
  is "-U". An untracked file is "-N", or "-I" when git ignores it; `.git` is always "-I".
- Ignored paths come from `Snip.Ignore` (`.gitignore` files from the top of the working tree down,
  `.git/info/exclude`, the global excludes file the caller passes); a path under an ignored
  directory is ignored.
- A directory takes, per column, the highest-ranked status of the files under it, ranked
  N > M > D > T > U (measured: M+D is M, D+N is N, M+T is M, D+T is D, T+U is T, D+U is D, N+U is
  N; staged N+M is N, M+T is M, D+T is D). Ignored files do not count; a directory git ignores is
  "-I". A submodule (mode 160000) is clean while its directory exists.
- `GitRepositoryStatus.Open` returns null outside a repository, where eza prints no git column.
- A symbolic link checked out as a plain file holding its target (git's `core.symlinks false`,
  the Windows default) is unchanged while the file still holds that target; a different content
  is T. The executable bit is not compared in the unstaged column (git's `core.fileMode false`).
  These are the Windows answers the measurement gave; a Linux git with `core.symlinks true` or
  `core.fileMode true` can differ, and is left until a differential case shows it.
- Colours stay with `Snip.Eza.Render`; measured: "-" ESC[1;90m, N ESC[32m, M ESC[34m, D ESC[31m,
  I ESC[2m, T ESC[35m, U ESC[31m.

## Consequences

- The tracked statuses are computed once per repository; untracked files are found by walking a
  directory only when its status is asked for, stopping at the first untracked file.
- `GitRepositoryStatus.IsIgnored` is the check `Snip.Eza.Sorting` needs for `--git-ignore`.
