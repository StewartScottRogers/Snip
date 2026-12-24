# ADR-0065 — eza's --git-repos reads a repository's top by hand and colours main and master green

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-103)

## Context

`snip list --git-repos` and `--git-repos-no-status` must print eza 0.23.5's repository state and
branch for each listed directory. eza is EUPL-1.2, so its source is never read (ADR-0003). On
2026-12-17 the pinned `eza.exe` (Windows x64, `[+git]`) was run with
`-l --git-repos --no-time --no-user --no-filesize --no-permissions`, with and without
`--color=always`, on repositories git built in a temporary directory:

- A repository's top: state `|` (clean, ESC[32m) or `+` (any staged, unstaged or untracked
  change; ESC[1;33m). Only ignored untracked files leave it `|`.
- Branch: `main` and `master` in ESC[32m; every other branch (`dev`, `develop`, `topic`,
  `trunk`, `feature/long-name`) in ESC[33m; a detached HEAD `HEAD` in ESC[33m; an unborn
  branch `-` in ESC[1;90m, with the state still `|` or `+`.
- Not a repository's top - a plain folder, a file, a folder inside a working tree, a bare
  repository, a folder with an empty `.git` folder or a junk `.git` file: `- -`, both ESC[1;90m.
- A `.git` folder itself is its repository's top (`| main .git`), and a folder whose `.git` file
  says `gitdir:` another git directory is a repository with that git directory's index.

## Decision

`Snip.Eza.Git.Repos.GitRepositorySummaryReader.Read` returns a `GitRepositorySummary` (state,
branch kind, branch name). A directory is a repository's top when `GitRepositoryLocator.Find`
gives it as the working tree or as the git directory, and the git directory holds `HEAD` and its
common directory `objects` and `refs` (git's own test of a git directory). The state is
`GitRepositoryStatus`'s aggregated status of the top: clean when it is `--`. The branch comes
from `GitReferenceReader.ReadHead`. The kind (`None`, `MainOrMaster`, `Other`, `Detached`)
carries the colour choice; the colours and the padding to the widest branch are left to
`Snip.Eza.Render`, as ADR-0059 left the --git colours.

## Consequences

- A bare repository is `- -`, as measured, since eza shows no status for it.
- A git directory that cannot be read (a corrupt object) raises rather than printing `- -`;
  this was not measured and is left until a case shows eza's answer.
  Replaced by ADR-0326: it prints `- -`.
