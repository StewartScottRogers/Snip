# ADR-0383 — An ignore file that was found is read only when it is a regular file

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-721)

## Context

`DiskIgnoreFileSystem` read whatever `File.Exists` finds, which on Unix includes named pipes and devices. Measured on Linux with rg 16.0.0,
fd 10.5.2 and eza 0.23.5 (`--git-ignore`, `--git`, `--code`), each kind of file in each place; "waits" is no answer in 4 seconds:

| In place of | pipe without a writer | link to `/dev/zero` |
|---|---|---|
| the global excludes file | rg, fd pass over it; eza waits | all pass over it |
| `.git` | all pass over it | all pass over it |
| `~/.gitconfig`, `$XDG_CONFIG_HOME/git/config`, the file `GIT_CONFIG_GLOBAL` names | all wait | rg, fd do not end; eza passes over it |
| `.gitignore`, `.git/info/exclude` | all wait | rg, fd do not end; eza passes over it |
| `.ignore`, `.rgignore`, `.fdignore`, `--ignore-file` | rg, fd wait | rg, fd do not end |

- A link counts as what it leads to. A socket, a directory, `/dev/null`, a link to itself and an unreadable file hold no rules for rg and fd in any
  of these places; only `--ignore-file` reports them, `/dev/null` excepted, and rg an unreadable `.git`. rg and fd apply a file of 200 MB.
- `snip` waited, or ran out of memory and aborted, in each of these places in `search`, `find` and `list --code`, but for the global excludes
  file in `find` and `.git` in `list --code`. `list --git-ignore` without `--code` already read regular files only.
- With a writer, rg and fd read a pipe to its end: `--ignore-file <(...)` and `GIT_CONFIG_GLOBAL=<(...)` work.
- `rg --debug` names a global excludes file only when it read it, and is silent about one it could not read.
- With `HOME` not set or empty, rg and fd use the home directory of the account database, and none for a user without an entry. .NET answers
  `/` for that user, so `snip find` read `/.gitconfig`. On Windows both use `USERPROFILE`, then the account's; never `HOME`.

A command line that waits can be stopped with Ctrl+C. A call through the MCP server or the .NET API cannot, and whoever made a
directory, by unpacking an archive for instance, chose what stands in the place of its `.gitignore`.

## Decision

- **A file that was found is read only when it is a regular one** (`IIgnoreFileSystem.ReadFile`): every ignore file of a directory, `.git`,
  the global excludes file, `~/.gitconfig`, git's configuration in `XDG_CONFIG_HOME` and a repository's own. Anything else counts as absent, for every
  command and host, also where the upstream waits. No upstream's answer is lost but that of a pipe that something writes to.
- **A file that the caller named is read whatever it is** (`ReadNamedFile`): `--ignore-file`, and the ones that `GIT_CONFIG_GLOBAL` and
  `GIT_CONFIG_SYSTEM` name. There a pipe is an ordinary use, and without a writer it waits as in rg. A call through the MCP server that names such a
  pipe is BL-862. What is no regular file may hold 64 MiB; more is an error, where rg would not end.
- **The kind is asked before the file is opened and again of the open file.** The first keeps a pipe from being opened, which waits; the second
  keeps a file exchanged in between from being read. A pipe put there in between can still make the opening wait.
- **`AccountHomeDirectory` asks `getpwuid_r`** outside Windows, for `snip search` and `snip find`.
- `Locate` takes a repository's configuration as an argument of its own. eza's port passed it as `GIT_CONFIG_GLOBAL`'s, which is now a named file.

## Consequences

Good: no file in a searched directory can make `snip` wait or run out of memory by its kind. Bad: a `.gitignore` or `~/.gitconfig` that is a pipe
with a writer is not applied, as it is upstream. Not measured: macOS, and Windows but for the global excludes file and the home directory.
