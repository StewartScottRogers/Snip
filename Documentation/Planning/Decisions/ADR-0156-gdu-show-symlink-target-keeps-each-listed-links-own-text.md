# ADR-0156 — gdu's --show-symlink-target keeps each listed link's own text

- **Status:** Accepted
- **Date:** 2026-12-18
- **Decided by:** Claude under Stewart's delegation (BL-134)

## Context

gdu 6.0.0's `printItem` (`internal/stdout/print.go`, MIT, tag v6.0.0) replaces a directory
listing's name with `cyan(name) + " -> " + target` when `--show-symlink-target` is on and the item
has a symlink target. The scan (`pkg/analyze/entry.go`, `resolveFile`) sets that target from
`os.Readlink` for every entry whose directory entry type is a symbolic link, before and whatever
`-L` decides, so a followed link keeps its own text. A scanned root is not resolved there and has
none. ADR-0058 and ADR-0148 left the option out because Snip's scanner kept no link text.

Measured on 2026-12-18 with the pinned releases, an empty `--config-file`:

- Linux (`gdu_linux_amd64` in WSL Ubuntu), to a pipe: `@      11 B up -> ../real.txt`,
  `@      37 B abs -> /home/.../v/real.txt`, `@      11 B broken -> nothere.txt`,
  `@       1 B dlink -> d` (a link to a directory), the text byte for byte (a tab stays a tab);
  `-C` and `--no-prefix` put the target after the name as usual. `-L` keeps the text on followed
  links (`      100 B rel -> real.txt`). A root link (`gdu v/rel`), `--top` and `--depth` paths
  show no target.
- Linux on a pseudo-terminal: the name alone is painted bold cyan,
  `@      ESC[33;1m11ESC[0;22m B ESC[36;1mupESC[0;22m -> ../real.txt`.
- Windows (`gdu.exe`): symbolic links show the same way (`rel -> real.txt`, the absolute target
  with backslashes); a directory junction shows no target and flag ` `, because Go does not report
  a junction as a symbolic link.

## Decision

- `DiskFile.SymlinkTarget` holds the link's own text; `DirectoryScan` sets it for a child whose
  entry is a symbolic link, from the entry before following, through a new seam member
  `IScanFileSystem.ReadLinkText`. Roots get none.
- `ReadLinkText` is a default interface member reading `FileSystemInfo.LinkTarget`, the raw text
  as `os.Readlink` gives it; the in-memory fakes override it. It is a default member so the real
  disk reads it without changing `SystemScanFileSystem`, which BL-100 held at the time.
- `Snip.Gdu.Report`'s `SymlinkTargetText` builds `name -> target` for both formatters; the plain
  one passes the name through, the coloured one paints it with `BoldColourText.Cyan`
  (`ESC[36;1m`). `TextListingOptions.ShowSymlinkTarget` carries the option from the command hub.

## Consequences

`snip disk -npa --show-symlink-target <dir>` prints gdu's lines on Linux, macOS and Windows for
symbolic links. On Windows a directory junction is still taken as a symbolic link by the scanner
(flag `@`, and now a target): that kind difference predates this decision and belongs with the
scanner's entry kinds in `SystemScanFileSystem`. ADR-0219 ended it.
