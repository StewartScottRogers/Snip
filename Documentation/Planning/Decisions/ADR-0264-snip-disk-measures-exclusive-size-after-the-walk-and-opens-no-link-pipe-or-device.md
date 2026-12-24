# ADR-0264 — snip disk measures exclusive size after the walk, and opens no link, pipe or device

- **Status:** Accepted; replaces ADR-0132's answer for `--show-annexed-size` and `--exclusive-size`
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-282)

## Context

gdu 6.0.0 (MIT, tag v6.0.0: `internal/annex`, `pkg/analyze/symlink.go`, `pkg/analyze/internal/extent`) reads a git-annex file's size
from its link's text, and `--exclusive-size` splits a file's disk usage into the bytes it alone uses and those it shares: through
the `FS_IOC_FIEMAP` ioctl on Linux and `getattrlist`'s private size on macOS. Elsewhere it ignores the option.

Measured on Windows and Linux: `-A` changes nothing without `-L`, and with it only a broken link whose text holds
`.git/annex/objects`. The first field of the key that starts with `s` is the size; one that is not a 64-bit number gives 0. Linux
keeps the link's own disk usage, Windows takes the size for that too.

## Decision

- The key is read from the text alone. The target is never opened.
- `--exclusive-size` runs over the finished tree, once archives are browsed, because gdu does not measure an archive it shows
  by its contents. `--sequential` and `--max-cores` bound how many files are measured at once.
- A path is opened only when `lstat` says it is a regular file, and then with `O_NOFOLLOW` and `O_NONBLOCK`. gdu opens a followed
  link's own path and lets the system follow it; Snip resolves the link first and opens the file it leads to.
- The extent map is read 256 extents at a time, as gdu does, into one buffer that is reused, so a fragmented file costs no memory.
- As in gdu, a file system that answers `EOPNOTSUPP` or `ENOTTY` is not asked again in that scan, and every file that cannot be
  measured keeps its allocated blocks.
- `-o` writes the shared bytes as `shsize`; a scan stored with `--db` loses them, as gdu's SQLite storage does.

## Consequences

- Linux was compared with gdu on a fixture without shared extents, one file having over 256 extents, and on tmpfs, which has no
  extent map.
- **Shared extents were measured on Linux** (BL-677, 2026-12-24), on an XFS and a btrfs disk that the Integration tests workflow makes
  on GitHub's runner: `GduSharedExtentsDifferentialTests` found no difference between `snip disk` and gdu in the listing, the total and
  `shsize`, and both gave what `filefrag` reads. It has whole clones, clones with the first, middle or last part changed, a clone of a
  clone, clones inside and outside the scanned folder, a deleted original, a hard link to a clone, files with holes, empty files and, on
  btrfs, compressed ones, which count uncompressed. gdu's terminal UI has no column for the shared bytes.
- The file systems differ, and both programs follow them: once a part of a clone is changed, the original owns its old part on XFS, while
  btrfs still counts the whole extent as shared.
- **macOS is not compared with gdu yet.** The macOS job of the Integration tests workflow downloads the pinned gdu from BL-869 on, and
  the tests then compare both on APFS clones; no run of it has been read (BL-869). What `snip disk` alone answered there is BL-870's.
- A C library other than glibc, or a processor whose `struct stat` Snip does not know, leaves every file's usage as it is.
