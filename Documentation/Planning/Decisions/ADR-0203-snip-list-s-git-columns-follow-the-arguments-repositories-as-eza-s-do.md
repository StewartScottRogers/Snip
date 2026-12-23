# ADR-0203: snip list's git columns follow the FILE arguments' repositories, as eza's do

- Status: Accepted
- Date: 2026-12-22
- Decided by Claude under Stewart's delegation (BL-288)

## Context

`Snip.Eza.Git` already computed a file's status and a repository's state and branch (ADR-0059, ADR-0065). Wiring
`--git`, `--git-repos`, `--git-repos-no-status` and `--git-ignore` into `snip list` needed the rules for when eza
shows a column and which repository answers for a path. eza is EUPL-1.2, so its source is never read. They were
measured on 2026-12-22 on the same repositories with the pinned Windows x64 release and the Linux x86_64 musl one.

## Decision

- **Only the repositories the FILE arguments are in are read**, in the order given. `eza --git .` above a repository
  shows no status anywhere, `-R` and `-T` included, and `--git-ignore` leaves nothing out there. An argument inside a
  repository already read adds none, and the first one read that holds a path answers for it.
- **Finding a repository.** A `.git` folder without `HEAD`, `objects` and `refs` is passed over; a `.git` file that
  names no git directory ends the search with no repository.
- **The `--git` column** is in a directory's listing when that directory is in a repository read, and in a listing of
  arguments (or a tree) when any of them is. An entry in no repository shows `--`.
- **The `--git-repos` column** is in every listing of a run or in none: it needs one argument that is the top of a
  working tree, or that directly holds one, a bare repository or a `.git` folder.
- **`--git-repos-no-status`** shows a directory's branch alone, but `- -` for a file or a link. `--git-repos` wins.
- **`--no-git` and `EZA_OVERRIDE_GIT`** (any value, empty included, `EXA_OVERRIDE_GIT` too) remove the columns.
  Neither stops `--git-ignore`, which never leaves out an argument.
- **A repository that cannot be read** (a broken index or `HEAD`) keeps the column, with `--` for every entry.
- **The builds differ below a link**: listing a link to a repository gives each entry its status on Linux and `--` on
  Windows (a junction). `EzaHost.Windows` chooses; macOS, for which eza publishes no build, follows Linux.
- **Colours**: `ga` N, `gm` M, `gd` D, `gt` T, `gi` I, `gc` U, `Gm` main and master, `Go` any other branch and a
  detached HEAD, `Gc` clean, `Gd` changed, and `xx` for every `-`. Their defaults are held by `EzaGitCells`, which uses
  a key's theme style only when a variable sets it.

## Consequences

- `EzaRowRenderer` is made per listing, since the columns can differ between two listings of one run.
- `EzaGitIgnoreSource` remembers the directory read last, because `EzaEntryFilter` asks about an entry by name only.
- Statuses that `Snip.Eza.Git` itself computes differently from eza are left to BL-571: an ignored
  directory holding a tracked file, `core.ignorecase`, entries inside a nested repository, and a repository whose
  objects are missing.
