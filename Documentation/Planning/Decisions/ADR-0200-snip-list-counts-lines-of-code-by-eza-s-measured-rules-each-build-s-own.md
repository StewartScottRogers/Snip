# ADR-0200: snip list counts lines of code by eza's measured rules, each build's own

- Status: Accepted
- Date: 2026-12-22
- Decided by Claude under Stewart's delegation (BL-287)

## Context

eza 0.23.5's `--code` prints a table of lines of code by language and `--loc` adds a language, a count and
a share to the long view. eza is EUPL-1.2, so its source is never read. The list of dependencies the pinned
binary embeds names no counting library (no tokei, no hyperpolyglot), so there was no third party's source
to read either and no further licence to record: the counter is eza's own, and only its behaviour could be
used. Its man page says the walk honours `.gitignore` and that a share is of "the whole tree" or "the git
repository if one is present".

It was measured on 2026-12-22 with the Windows x64 release, and with the Linux x86_64 musl release in a
container with no network. Every extension of one to three letters and digits was tried (47,988 names),
then about 1,000 longer ones and whole file names taken from ripgrep's and bat's lists.

## Decision

- **A new part, `Snip.Eza.Code`**, holds a table of 52 languages (extensions, whole names, comment tokens),
  a line counter, the walk, the table and the `--loc` cells. A language comes from the name alone.
- **One small line reader serves every language**, because eza's does: line tokens, block pairs that do not
  nest, and `"` strings that end with their line. It is eza's answer, not each language's grammar: a Lua
  `--[[` block, a Rust nested comment and a `'/*'` are miscounted as eza miscounts them.
- **`--code` ignores every listing option** (`-a`, `-I`, `-L`, `-d`, `-D` and the rest). Names starting with
  `.` are always left out, a file given by name is always counted, links never are, and a file that is not
  UTF-8 or cannot be read is left out silently.
- **A share in `--loc` is of the code of the entry's own listing**: the directory listed, or the arguments
  listed together, counted to the bottom. This is what the binary does; the man page's "git repository" is
  only the ignore rules.
- **The two builds are followed where they differ**, chosen by `EzaHost.Windows`:
  - Only the Windows build groups digits (`1,234`; the Linux build prints `1234` in every locale tried).
  - The Linux build applies git's ignore rules as git does. The Windows build applies only the
    `.gitignore` at the top of the working tree, `info/exclude` and the global excludes, and matches them
    against absolute paths: `/build` and `src/gen` ignore nothing, and a pattern that names a directory
    above the repository ignores everything. ADR-0002 asks for eza's answer, so this is reproduced, with
    `Snip.Ignore` reading a pretended repository whose top is above every drive.
  eza publishes no macOS build; macOS follows Linux.

## Consequences

- `ListedEntry`, `LongColumn` and `LongColumnChoice` in `Snip.Eza.Render` gained three columns, between the
  size and the blocks.
- Known limits. An extension of four or more characters that eza knows and the lists did not hold would be
  missing. On Windows eza did not apply the `.gitignore` of a repository made with `--separate-git-dir`,
  though it does in a linked worktree; Snip applies it in both. The global excludes file is found by
  `Snip.Ignore`'s ripgrep-like reader, which does not read a configured path that holds a space. A Windows file name ending in a
  dot (`Makefile.`), which .NET's paths drop, shows the language and count of `Makefile` in `--loc`.
  A `!name` line that no earlier pattern matches has no effect in eza, and does in Snip; it shows only when
  counting starts inside an ignored directory.
- eza's Linux build was measured before the port was written, and the port's Unix answers are pinned by unit
  tests to those measurements; the port itself has not been run beside that build.
