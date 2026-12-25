# ADR-0430 — The ignore files above a search path are those of its real path

- **Status:** Accepted
- **Date:** 2026-12-25
- **Decided by:** Claude under Stewart's delegation (BL-959)

## Context

`IgnoreDirectory.OpenRoot` took the directories above a search path, and their names, from the path as it was typed. On Windows `snip find x SUB`
and `snip search x SUB` therefore missed the rule `/sub/d.txt` of a `.ignore` beside the folder `sub`, and searched what the user ignores. Measured
on Windows with rg 16.0.0 and fd 10.5.2:

- Both resolve the search path once with Rust's `canonicalize`, which follows every link and gives each name its letter case on disk. The ignore
  files above it, and the repository it is in, are those of that path; anchored rules match that path.
- So a search path through a junction or symbolic link gets the rules above its target, not those beside the link.
- When a path has no real path, no directory above it counts.
- The search path's own ignore files, those below it, `--ignore-file`, the global excludes file and every printed path use the path as typed.
- rg names an ignore file above a search path by its real path, with `\\?\` on Windows, and reads it once for several search paths.

eza 0.23.5 has rules only from the top of the working tree down, which its port opens as the search root without parent directories. fzf reads no
ignore files.

## Decision

- **`IIgnoreFileSystem.FindRealPath`** answers for a directory, and `OpenRoot` asks it once per search root, never per entry. It is not asked when no
  ignore file above the root could matter, as with `-uu`.
- **The disk asks the operating system** as `canonicalize` does: `GetFinalPathNameByHandleW` on Windows, for a handle opened without any access, and
  `realpath` elsewhere. Loops of links, shares that do not answer and folders kept case-sensitive then behave as they do for the upstreams. Resolving
  names one by one in .NET would need the right to list each folder above.
- **Without a real path no directory above the root counts**, as upstream. Falling back to the typed path would apply other rules than fd and rg do.
- **The default answer is the path itself**, so the views of eza's port, which show a repository's files at pretended paths, stay as they are.
- `snip search` no longer rewrites a typed path to look like rg's: the real path is already the one name each file has.

## Consequences

Good: a search path in any letter case, form or through a link has fd's and rg's rules and messages. Bad: one more system call per search root.
Not measured: Linux and macOS, where the code follows `realpath`, which Rust calls too.
