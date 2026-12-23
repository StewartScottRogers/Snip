# ADR-0315 — snip disk's r key scans without checking first, and a stopped rescan replaces the listing

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-538)

## Context

gdu's `r` scans the listed directory again. By then the directory may be gone, may be a file or a link, or may refuse to be
read, and the user may stop the scan part-way. The pinned gdu 6.0.0 (`gdu.exe`, Windows x64) and `snip disk` were run with
the same keys on the same trees in a Windows pseudo-terminal on 2026-12-23 and their screens compared; gdu's
`internal/tui` and `internal/session` at v6.0.0 (MIT) give the rest.

- A directory that is gone, renamed, a file, a link that leads nowhere or unreadable is not an error: it is listed empty,
  and has the flag `!` in the directory above. A directory that is now a link lists what the link leads to.
- Esc and Ctrl+C keep what the stopped scan found. It replaces the old listing, and the totals above follow. The old
  listing is not kept.
- The first row is selected afterwards. The order, the columns and the ignored rows, which gdu knows by their index, stay.
- Over several roots, `r` at `(multiple)` scans them all, by the source in name order; in one of them it scans that one.
- In an export opened with `-f`, `r` scans the path the export names, on the disk.

## Decision

- `r` does the same. A stopped rescan is not made safer than gdu's, though it loses the complete listing: another `r`
  brings it back, and a second behaviour would have to be explained (ADR-0002).
- `DirectoryScanner.ScanAsDirectoriesAsync` scans roots without checking them, and gives a root it cannot read as an
  unreadable directory. Every scan of the terminal UI uses it. The first one is checked before the UI starts, as gdu does.
- The new scan goes into the tree on the UI's thread, through `DiskDirectory.ReplaceWithNewScan` (ADR-0197). A screen is
  therefore never drawn from a half-changed tree, and the UI waits while the totals are added up.

## Consequences

- The export's names decide what `r` reads, but nothing more than reading follows from it.
- What a stopped scan keeps still differs in detail from gdu's, for the first scan as for `r`; that is a task of its own.
- Hard links and names that are not UTF-8 were not compared: gdu knows no hard links on Windows, where names are not bytes.
  Unit tests cover both.
