# ADR-0466 — snip list finds git's configuration where eza does, not where ripgrep does

- **Status:** Accepted; amends ADR-0383 for eza's port
- **Date:** 2026-12-26
- **Decided by:** Claude under Stewart's delegation (BL-908)

## Context

`snip list` took git's global excludes file from `GitGlobalExcludesFile.Locate`, which answers as ripgrep does (ADR-0013),
and its settings from a fixed list of three files. eza 0.23.5 reads more places than either, differently on Linux and on
Windows, and differently for `--git` than for `--code`. The measurements are listed in `Documentation/Product/Upstreams/Eza.md`.

## Decision

- **`GitUserFileSearch` in `Snip.Eza.Git` is eza's one answer**, for the settings and for the excludes file, for `--git`,
  `--git-ignore`, `--git-repos` and `--code`. `GitGlobalExcludesFile.Locate` stays ripgrep's and fd's alone, and loses the
  argument that only eza passed.
- **The excludes setting is read by the port's git configuration parser**, so quotes, comments and `include` count as in eza.
- **A configuration or excludes file that is a directory, a device, a pipe or unreadable counts as absent.** eza does the
  same, but waits at a pipe; snip does not (ADR-0383). This also holds for the file that `GIT_CONFIG_GLOBAL` or
  `GIT_CONFIG_SYSTEM` names, which ripgrep's port reads whatever it is.
- **An MCP call heeds these files and variables too.** They are not option settings: they say what git says about the files
  listed, and where that is written, which ADR-0440 keeps (git's excludes for `snip list`; `HOME` and the like).
  A variable is read through the host's reader, which `UserSettingsGate` limits.
- **On Windows the system's file is that of the git on `PATH`.** A Git that is installed but not on `PATH` is not looked for.

## Consequences

Good: what git ignores for the user, `snip list` ignores where eza does. Bad: the three places eza and ripgrep differ now
show as differences between `snip list` and `snip search`, as between the upstreams. Not measured: macOS, which is given
Linux's answer.
