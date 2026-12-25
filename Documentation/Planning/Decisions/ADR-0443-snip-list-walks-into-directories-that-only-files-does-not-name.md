# ADR-0443 — snip list -R -f walks into directories it does not name, and filters that cancel each other list everything

- **Status:** Accepted
- **Date:** 2026-12-25
- **Decided by:** Claude under Stewart's delegation (BL-801)

## Context

`snip list -R -f` listed the files of the argument alone, and `-f --no-symlinks` left out what eza 0.23.5 lists. eza is EUPL-1.2, so the
rules below come only from running the pinned binary: every combination of `-f`, `-D`, `--show-symlinks` and `--no-symlinks` with `-1`,
`-l`, `-G`, `-R` and `-T`, and with `-L`, `-a`, `-A`, `-aa`, `-I`, `-r`, `--git-ignore` and `--follow-symlinks`, on Linux in a container,
and most of them on Windows with symbolic links and junctions.

## Decision

- **Where directories are entered (`-R`, or a tree), `-f` keeps everything**, whatever `-D`, `--show-symlinks` or `--no-symlinks` say.
  A tree draws it all. A recursion walks into each directory and lists every other entry, links to directories included, but does not
  print the directories' names. `-L` counts as without `-f`, so `-R -L 1 -f` still lists those links.
- **Elsewhere these cancel each other and list everything:** `-f` with `-D`, `-f` with `--no-symlinks`, and `--show-symlinks` with
  `--no-symlinks`, with or without `-D`. ADR-0057 had `-D --show-symlinks --no-symlinks` list directories only; measured
  again on both platforms, it lists everything. `-l -G -T` draws no tree, so it filters as here unless `-R` is given.
- **`.` and `..` under `-aa` are filtered like entries:** as directories, so `-f` leaves them out where it leaves out directories, and `-I`
  where it matches them; `--git-ignore` never does. In a directory reached through a link, `.` is that link and is filtered as one that leads nowhere;
  eza takes an absolute link, as every junction is, for one that leads to a directory (`KnownDifferences.txt`).
- The filter keeps (`EzaEntryFilter.Keeps`) what is walked, and says apart whether its name is printed (`EzaEntryFilter.Prints`).

## Consequences

- With no `-L`, `--follow-symlinks` still stops at a link back into the walk, where eza goes on (ADR-0074). A directory that
  cannot be read is reported and the rest are listed, as before.
- macOS was not measured, because eza publishes no binary for it. It follows the Linux rules.
