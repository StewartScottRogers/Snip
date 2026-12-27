# ADR-0397 — snip find opens each walked entry by the name its folder lists on Windows

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-915)

## Context

Windows drops dots and spaces from the end of a name it is given, so `a.` opens `a`. WSL, Git and a `\\?\` path can make files that keep
such names. `snip find -t e` then named `a.`, which is not empty, because `a` is, and listed the files of `e` under `e␠` (`␠` is a space).
People delete what these filters print.

Measured on Windows with the pinned fd 10.5.2, ripgrep 16.0.0 and fzf 0.76.0:

- fd takes size and time from the folder's listing, so they are the entry's own.
- fd and ripgrep list a folder as `name\*`. Windows then keeps a space at the end of `name` and drops a dot: `e␠` lists itself, `d.` lists `d`.
- fzf opens the folder by its plain name: `e␠` lists `e`.
- `fd -a` first makes the search path what Windows makes of it, so `-a "" e␠` lists `e` and prints `…\e\one`. It takes `\\?\` off and changes nothing else.
- `fd -L` looks once more, by its plain path, at a link to nothing. `gone.` is then an error, unless `gone` is a link too.

## Decision

- **`ListedPath` in `Snip.Walk` writes the path to open**, behind `\\?\`: `OfEntry` for an entry of a listed folder, `OfFolder` for listing a
  folder as fd and ripgrep do, `OfPlainPath` for what Windows itself finds. Elsewhere each returns the path unchanged. It is in `Shared`
  because ripgrep needs it too (BL-916), and a port may not use another's `WindowsExactPath` (ADR-0004), which follows duff's rules, not these.
- **A port chooses how folders are listed:** `new DiskWalkFileSystem(listsAsRust: true)` for fd. The default stays the plain name, which
  `snip fuzzy` needs to match fzf.
- **`snip find` matches fd, also where fd reads a neighbour.** A folder `d.` lists the files of `d`, as `d.\one`, and
  `d.`'s own files are listed only for the search path `\\?\…\d.`. An entry is always judged by the size and time of the file its folder lists.
- **A followed link is judged by the file its target names exactly**, so a link to `a.` is not taken for one to `a`.

## Consequences

- A script that deletes what `snip find` prints must use exact names: `del a.` deletes `a`. Put `\\?\` before the full path.
- A search root that is a bare device name, such as a folder `CON`, is walked; fd refuses it. No file is taken for another.
- `snip search` lists folders the same way and takes a walked file's length by `ListedPath.OfEntry`, but opens it and reads its times by its
  plain path, as rg does, so `b ` shows the text of `b` (BL-916).
