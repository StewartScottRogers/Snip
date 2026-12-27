# ADR-0326 — snip list reads a stranger's .git folder as eza does, within bounds

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-571)

## Context

`snip list --git`, `--git-repos` and `--git-ignore` read the `.git` of whatever folder is listed, and whoever made that
folder chose what stands there. ADR-0059, ADR-0065 and ADR-0203 settled the statuses of ordinary repositories. This one
covers ignored folders holding tracked files, nested and damaged repositories, settings, and hostile ones. eza is EUPL-1.2, so
its source is never read (ADR-0003): everything below was measured by running the pinned eza 0.23.5 on
repositories made for it, on Windows and Linux.

## Decision

**What is not tracked** (`GitWorkTreeFolders`)
- A folder a pattern ignores is `-I` with all in it, unless a tracked path is in it. Then git goes through it: an untracked file
  directly in it is `--`, and a folder in it with no tracked path is `-I`. A pattern such as `*` ignores the top in the same way.
- An untracked folder holding anything named `.git`, even empty or junk, is `-N` with `--` for all below it, or `-I` throughout
  when it holds no file git would keep.
- A `!` line counts only when it has a wildcard or an earlier line of the same file ignores that path (`EffectiveIgnoreLines`).

**What eza opens** (`GitRepositoryFormat`): a git directory with `HEAD`, `objects` and `refs`, whose configuration parses, of
format 0, or 1 with known extensions. Anything else has no column. A repository that opens but whose index, HEAD, refs
or objects are damaged has `--` for every entry and `- -`. A missing HEAD commit or root tree is read as an empty HEAD.
`--git-repos-no-status` reads only the branch, so it needs neither the index nor the working tree.

**Links** (`EzaRealPaths`): an entry's status is that of the path it leads to; a link to a folder shows only what git has for the
folder itself. On Windows names take the case they have on disk. A repository answers for each path
that starts with the argument it was read for, as both were typed, or that leads into its working tree. A link that leads nowhere has a
status only when its path starts with the argument and passes through no other link; as an argument it finds a repository on Windows alone.

**Included files** (`GitConfiguration`, `GitIncludeCondition`; BL-937, measured on Windows)
- `include.path`, with no subsection, and `includeIf.<condition>.path` when the condition holds, in the user's and the
  repository's configuration alike. An included file counts against the bounds below, and is read only when included.
- `gitdir:` and `gitdir/i:` match the git directory, with links followed and names as they stand on disk. `./` starts in the
  folder of the file, `~/` in the home directory (neither escaped), another relative pattern at any depth, and a final `/` adds
  `**`. On Windows only a pattern with a drive letter is not relative. `*`, `?` and a class never match `/`.
- `onbranch:` matches the branch `HEAD` names, by the same rules; a detached `HEAD` is on none.
- Any other condition never holds. snip does not know the named classes such as `[[:upper:]]`, which eza does, and takes a
  pattern of more than 4,096 characters as never matching.

**Bounds, where snip does not follow eza**
- Only regular files are read, through `SystemRegularFile`. eza waits for ever on a named pipe in place of `config`, the index or
  a `.gitignore`; snip takes one there as unreadable.
- A path in the repository's files (`gitdir:`, `commondir`, alternates, an include, `core.worktree`), or a link, that leads from a
  local folder to a network share is not followed, so listing a folder makes no contact with another computer.
- An object is at most 256 MiB, HEAD at most 2,000,000 entries 255 folders deep, a path 4,096 characters, includes 10
  deep and 100 files, alternates 5 deep, and each submodule is looked into once. Past a bound the repository counts as damaged.
- Nothing is ever run: `core.fsmonitor`, hooks and filters are only text. eza was not seen to run them either.

## Consequences

- An object's bytes must give its id, a pack must match its index and the index its checksum, as in eza.
- On Linux .NET cannot open a file or folder whose name is not UTF-8: a tracked one is `--` even when it changed.
- An index path that starts with `/` makes the index damaged; eza accepts it.
- `packed-refs` that is junk gives `- -`, where eza shows `+ -`.
- This replaces ADR-0065's last consequence: a corrupt object prints `- -`.
