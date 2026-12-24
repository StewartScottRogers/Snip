# ADR-0043 — gdu's scanner builds its own tree model behind a file-system seam and a filter seam

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-083)

## Context

`Snip.Gdu.Scanner` ports gdu 6.0.0's analyzers (`pkg/analyze`): the tree every other gdu part
(report, JSON export, filters) uses. gdu 6.0.0 (`gdu.exe`, Windows x64) was measured on
2026-12-17 with `-np -o -` (the JSON export) on Gdu.md's fixture `t` and small extra fixtures:

- A directory's `items` is itself plus every descendant; a file is 1. A directory's `mtime` is the
  latest of its own and its descendants'.
- On Windows a directory's own entry is 0 bytes, except that a directory left with nothing counted
  in it (empty, or every entry filtered out) has an apparent size of 512 and a disk usage of 0.
  Disk usage equals the apparent size for files.
- Children are listed files first, then directories, each in name order, in both `--sequential`
  and parallel mode.
- Repeated roots count once; a root inside another is `directory <inner> is nested in <outer>,
  scanning both would count it twice` whichever comes first; a missing root is
  `GetFileAttributesEx <absolute>: The system cannot find the file specified.` (`... path
  specified.` when its parent is missing). With several roots a file root becomes an unreadable
  directory of apparent size 512 flagged `!`, and gdu prints `gdu: cannot read directory '<path>': <reason>`
  and carries on.

## Decision

- The tree is `DiskItem` (`DiskFile`, `DiskDirectory`), with gdu's `asize`, `dsize`, `items`,
  `mtime`, flag, and `ino`/`dev` where known. Several roots sit under a virtual top level with an
  empty name; one root is the tree's root, a file when the root is a file.
- The file system is `IScanFileSystem`; `SystemScanFileSystem` is `System.IO`. The filter seam is
  `IScanFilter` (`IncludesDirectory`, `IncludesFile`), which BL-084's filters implement; an
  excluded directory is not in the tree at all.
- Totals are added up after the walk, in one depth-first pass in child order
  (`DiskUsageTotals`), so the parallel walk and `--sequential` give the same tree, and a file with
  several hard links (an inode and a link count above 1) counts its size once, flagged `H`.
- Errors carry Go's wording: Windows' as measured; Linux and macOS's from Go's `os.Stat` and
  `os.ReadDir` texts (`stat <path>: no such file or directory`, `open <path>: permission denied`,
  `readdirent <path>: not a directory`), pinned by unit tests on each wording, not yet measured.
- `--max-cores` outside 1 to the processor count means the processor count; it bounds how many
  directories are read at once. `--no-cross` leaves out every mount point (`DriveInfo`) strictly
  inside a root, as gdu adds nested mount points to its ignored paths. `--follow-symlinks` counts a
  link to a file as that file; a link to a directory or a broken link stays a link.
- The base class library exposes no inode, link count or allocated block count, so
  `SystemScanFileSystem` detects no hard links, and on Linux and macOS takes disk usage as the
  apparent size rounded up to 4096-byte blocks and a directory's own entry as 4096 bytes. This is
  exact on Windows (gdu reports the same there) and an approximation elsewhere; BL-100 is filed to
  read `stat` exactly on Linux and macOS.

## Consequences

- Every gdu part builds on one tree type, and its tests run in memory through the seams.
- Linux and macOS disk usage and hard-link counting are not exact until the follow-up lands.
