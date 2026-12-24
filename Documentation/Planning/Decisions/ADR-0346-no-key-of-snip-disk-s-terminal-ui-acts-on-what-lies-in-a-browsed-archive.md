# ADR-0346 — No key of snip disk's terminal UI acts on what lies in a browsed archive

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-605)

## Context

With `--archive-browsing` gdu 6.0.0's terminal UI lists zip, jar and tar files as directories. An item in one has a path below the
archive file, which leads nowhere on the disk, until the archive is replaced by a directory: then it can lead to a real file. gdu
answers `d`, `e`, `b` and `v` in an archive with an error, before any other check. Measured on Linux with files made for it:

- `o` gives the path to the system's opener all the same. With a directory in the archive's place it opened the real file there.
- With `--db x.sqlite` gdu does not know what it lists for an archive. `d` then tries the path: it failed while the archive was a file
  (`not a directory`), and deleted the real file once a directory was in its place.
- On the archive itself `d` deletes the file, and `e` is refused: `items inside a browsed archive cannot be changed`.

## Decision

- **gdu's flags `Z` and `T` tell what is of an archive** (`DiskDirectory.IsOfArchive`, `DiskItem.LiesInArchive`). Only the archive
  reader gives them, and the database keeps them, so a stored listing answers as a fresh one: safer than gdu's.
- **`d`, `e`, `b` and `v` give gdu's errors, first of all**, and the deleter itself refuses whatever has an archive above it, at any
  depth. So a directory in an archive that `r` read from the disk, where a real one is by then, is refused too.
- **`o` is refused in an archive**, unlike gdu: `Error opening: <path>: it is inside an archive`. On the archive itself it opens the file.
- **`d` on the archive deletes what has its name by then**, as gdu does and as for every file. In a listing from an earlier run
  (ADR-0328) the archive is compared as the file it is: kind, size and time. What it holds is not looked for on the disk.
- **Stopping a scan also stops the reading of archives.** Those not read whole by then stay files, as in gdu.
- **What `r` cannot read in an archive has no size**, as measured, where a directory outside one has 512 bytes.

## Consequences

- Names in an archive are drawn as every name is: control characters are left out, as gdu's screens show. BL-732 may be stricter.
- An imported export does not tell what lay in an archive, in gdu as in snip: its items are looked for on the disk like any others.
- A key ported later (`D`, `i`, `E`) has to ask the same questions first. gdu refuses `D` in an archive with the text it has for `d`.
