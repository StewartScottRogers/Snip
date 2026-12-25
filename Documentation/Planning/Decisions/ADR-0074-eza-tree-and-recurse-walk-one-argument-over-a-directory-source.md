# ADR-0074: eza's --tree and --recurse walk one argument over a directory source

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-095)

## Context

`Snip.Eza.Tree` must walk directories for eza 0.23.5's `--tree` and `--recurse` views, with `-L`/`--level` and
`--follow-symlinks`. eza is EUPL-1.2, so every rule below comes from the pinned Windows binary's behaviour on a
fixture `r` holding `a.txt`, `b` (`c.txt`, `d` (`e.txt`), `up` -> `r`), `f` (empty), `lb` -> `r/b`, `lf` ->
`r/a.txt` and `z.txt`. Reading an entry's metadata from disk is BL-119's; drawing names, colours and the long
view is Snip.Eza.Render's; composing the arguments is the command's (BL-097).

## Decision

- **One argument per walk, over `IEzaDirectorySource`.** `EzaTreeWalker.Walk` returns `TreeLine`s (entry, path,
  depth, branch glyphs); `EzaRecursionWalker.Walk` returns `RecursionSection`s (directory path, depth, entries).
  Each directory's entries go through `EzaEntryFilter.Apply` then `EzaEntrySorter.Sort`, and only listed entries
  are walked into (so `-D`, `-I` and hidden-file rules prune the walk), but `-R -f` also walks directories it does not name (ADR-0443). `FileSystemDirectorySource` reads the
  disk with a metadata reader passed in, giving entries in ordinal name order so no walk depends on the
  platform's enumeration order (since ADR-0344 on Windows only; elsewhere in the directory's own order).
- **Tree drawing.** The root line has no branches; each entry gets `├── ` (more entries follow) or `└── ` (last),
  after its ancestors' `│   ` or four spaces. Paths join each name onto the argument as given with the platform
  separator (`Path.Join`).
- **Levels, as measured.** `--tree -L N` shows entries down to depth N (the argument's entries are depth 1;
  `-L0` shows the root line only). `--recurse -L N` lists a directory below the argument only when
  its path as listed has fewer than N components, so the argument's own components use up levels: the first
  directories appear at `-L2` below `.`, `-L3` below `r`, `-L4` below `r/b`. A drive, a share, the root and `..`
  count one each (`C:\` is two, and a share always has its root); `.` and repeated separators count none (BL-572).
- **Recursion layout (`-1`).** `EzaRecursionLayout.Lines` writes each directory after the argument under a
  `path:` heading with a blank line before it; the argument's own heading only when eza lists several arguments
  (`r/b:`), with a blank line only when output came before it. Headings join with `\` on Windows (`r\b\d:`,
  `r/b\d:` for the argument `r/b`) and `/` elsewhere; each platform is pinned in its own test.
- **Symbolic links.** A link to a directory is walked into only with `--follow-symlinks`. A tree's root that is
  such a link shows as its own line without it; `--recurse` lists a link argument's contents (the command's
  `ListsContentsOf`) and walks only its real subdirectories.
- **Link loops.** With `--follow-symlinks` eza 0.23.5 has no loop check: it follows `r/b/up` -> `r` again and
  again until `-L` stops it (pinned), and with no `-L` it never returns (measured: still running after five
  seconds, its output growing). Snip follows loops exactly as eza does while `-L` bounds the walk; with no `-L`
  it does not enter a link whose target (`IdentityOf`, every link resolved) is a directory already being walked,
  listing the link as a leaf. A command that never ends is not a behaviour a script can rely on, so this is the
  simplest bounded answer that agrees with eza on every walk eza finishes.

## Consequences

- Several arguments are the command's: measured, `--tree` sorts all arguments together (`r\a.txt`, `r\b`, then
  `r\z.txt`, files and directories mixed, with no blank lines between trees), while `--recurse` lists the file
  arguments first and then each directory's sections. The root line and file arguments display with `\` on
  Windows (`r\b` for `r/b`), which the renderer draws.
- A walk with `--follow-symlinks`, no `-L` and a link loop differs from eza (which hangs); a differential case
  must not run it.
