# ADR-0066 — bat's change markers read the Git index and objects by hand and diff as xdiff does

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-117)

## Context

bat 0.27.0's `changes` style component and `--diff` (`src/diff.rs`, `get_git_diff`) ask libgit2 for
`diff_index_to_workdir` on one path with no context lines, and mark each hunk's lines: a hunk with no
old lines marks its new lines Added, one with no new lines marks Removed above line 1 (when it starts
at 0) or Removed below its start line, any other marks its new lines Modified. Snip is BCL only, with
no git process (ADR-0002, root CLAUDE.md), so the repository, its index, its objects and the diff are
all read and computed in `Snip.Bat.Decorations.UnitLibrary/Changes`.

Measured with the pinned bat 0.27.0 on 2026-12-17 in temporary repositories (Windows, git 2.56):

- Glyphs `+` added, `~` modified, `‾` (U+203E) removed above, `_` removed below, a space unchanged; with
  `--color=always` they are `ESC[32m`, `ESC[33m`, `ESC[31m` and `ESC[31m`, each closed by `ESC[0m`.
- A file outside a repository, untracked, or tracked and unchanged gets no `changes` column at all.
- Lines compare without their `\n` or `\r\n` ending: `a\r\n` equals `a\n`, and a last line without its
  newline equals the same line with one, even with `core.autocrlf=false`; `a\r` at the end of a file
  without a newline differs from `a`.
- Runs of changes slide as xdiff's `xdl_change_compact` slides them: inserting a third `x` after
  `x x` marks the last `x`; deleting `a b` from `c a b a b d` marks Removed below line 3; deleting one
  `a b` from `a b a b a b` while inserting `Z` after the first pair aligns to one Modified line 3.
- `--diff` prints only the lines within `--diff-context` (default 2) of a change; a file with no
  changes, outside a repository, untracked or not a file prints nothing, header included, exit 0.
- Verified on a repository repacked with `git repack -ad` (blobs as offset deltas in a pack): Snip's
  reader gives bat's markers.

## Decision

- `GitRepositoryLocator` walks up from the file's directory to the nearest `.git` directory, or `.git`
  file whose `gitdir:` names a linked worktree's Git directory (then `commondir` names the objects).
- `GitIndex` reads index versions 2, 3 and 4 (v4 prefix-compressed paths), stage-0 entries only.
- `GitObjectStore` reads loose objects, then version 2 pack indexes and packs, resolving offset and
  reference deltas (`GitDelta`), with `System.IO.Compression.ZLibStream`. A delta chain deeper than
  512 is treated as corrupt. All file reads go through the `IGitRepositoryFiles` seam.
- `LineDiff` is Myers' O(ND) algorithm after setting the common prefix and suffix aside, followed by a
  translation of xdiff's `xdl_change_compact` for both sides (its optional indent heuristic is not
  translated; every measured case above matches without it), then hunks without context.
- Content with a NUL byte in its first 8,000 bytes is binary and has no line changes, as libgit2
  reports no hunks for a binary file.
- Any unreadable or corrupt repository data makes the file's changes `null` (no column), as bat's
  `get_git_diff` returns `None` on a libgit2 error.
- No filter (`core.autocrlf`, `.gitattributes` `text`/`eol`, smudge/clean) is applied: the measured line
  comparison already ignores `\r\n` against `\n`, which is the case autocrlf exists for. SHA-256
  repositories, split indexes and `alternates` are not read: the file then gets no column.
- The path relative to the working tree is taken from `Path.GetFullPath`, not from resolving symbolic
  links as bat's `fs::canonicalize` does.

## Consequences

`Snip.Bat.Decorations` gives the wiring task (BL-111) `GitLineChanges.Read`, `LineChangeMarkers` (the
`ILineChangeMarkers` the `StylePrinter` draws, plus the coloured form) and `DiffContextLines` (which
inputs and lines `--diff` prints). A symbolic link into a repository, a SHA-256 repository, an index
with a `link` extension or a repository using `alternates` differs from bat; each is later work if a
differential test meets it.
