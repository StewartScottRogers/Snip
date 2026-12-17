# ADR-0013 — Find git's global excludes file as ripgrep does, not as git does

- **Status:** Accepted
- **Date:** 2026-12-16
- **Decided by:** Claude under Stewart's delegation

## Context

`IgnoreOptions.GlobalGitIgnoreFile` needs a path (ADR-0011). git finds it by parsing its whole configuration;
ripgrep does much less, and the two disagree on ordinary files. `rg --no-config --files` was run on small
fixtures. **That was ripgrep 15.1.0 on Windows, not the pinned 16.0.0**, which was not installed; BL-036 repeats it.

## Decision

`GitGlobalExcludesFile.Locate` gives ripgrep's answer:

- It looks in `~/.gitconfig`, then in `$XDG_CONFIG_HOME/git/config`, and otherwise answers
  `$XDG_CONFIG_HOME/git/ignore`. An unset or empty `XDG_CONFIG_HOME` means `~/.config`. The first file with the
  setting wins, even when the file it names does not exist.
- The setting is the first line that reads `excludesFile = <path>`, in any case and under any section. One quote
  at either end is dropped. A path holding a blank, or followed by a comment, is not recognised. Blanks include
  line ends, so the path may stand on the next line.
- Every `~` in the path becomes the home directory. A relative path starts at the working directory.
- Includes, the repository's own configuration and `GIT_CONFIG_GLOBAL` are not read.
- A path that is not UTF-8 makes its file count as having no setting.
- The home directory, `XDG_CONFIG_HOME` and the working directory are arguments. On Windows ripgrep's home is
  `USERPROFILE`; it ignores `HOME`.

## Consequences

Good: a port skips what ripgrep skips. Bad: a setting git honours, such as a quoted path with a space, is
passed over, as in ripgrep. Not measured: an unknown home directory (`~` then stays as written), a path that is
not UTF-8 on Linux and macOS, and fd.
