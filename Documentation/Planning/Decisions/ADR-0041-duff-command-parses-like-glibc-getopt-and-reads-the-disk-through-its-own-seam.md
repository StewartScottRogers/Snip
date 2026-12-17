# ADR-0041: snip duplicates parses like glibc getopt and reads the disk through its own seam

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-071)

## Context

`DuffCommand` wires duff 0.5.2's `main` and `src/duffdriver.c` (`process_args`, `process_path`,
`stat_path`, `process_directory`) to the Grouping (BL-069) and Verification (BL-070) parts. No
duff binary is pinned (ADR-0015, ADR-0032), so behaviour is read from the 0.5.2 source. Three
things the source leaves to the platform needed a choice:

1. duff calls the C library's `getopt`. Its diagnostics and whether operands may precede
   options differ: glibc prints `duff: invalid option -- 'x'` and
   `duff: option requires an argument -- 'd'` and permutes operands to the end; BSD libc
   prints `illegal option` and stops at the first operand.
2. `stat_path` needs `lstat` and `stat` with the file type (pipes, devices, sockets), size,
   device and inode. The BCL gives no file type beyond directory and link, and no inode.
3. Both parts already exist: Grouping's `DuffCandidateGrouper` compares byte by byte under `-t`
   itself, as duff's `compare_files` does, so Verification's `ByteComparisonClusterSplitter`
   is not needed between grouping and the report.

## Decision

1. Parse as glibc `getopt` does (without `POSIXLY_CORRECT`): bundled letters, an argument
   attached or in the next word, operands anywhere, `--` ending the options, glibc's two
   diagnostics with the program name `duff`. Linux is where duff is mostly built and run.
2. `DuffCommand` reads the disk through its own `IDuffFileSystem` (`GetStatus(path,
   followLink)`, `ListNames`). `DiskDuffFileSystem` calls the .NET runtime's
   `SystemNative_LStat` and `SystemNative_Stat` on Linux and macOS, as `Snip.Walk` already does
   for `stat`, and on Windows uses `FileInfo` with `Snip.Walk`'s `DiskWalkFileSystem.Follow`
   for the volume and file index. Windows has no pipes, devices or sockets among its files.
   An error's text is C's `strerror` text: the runtime's own on Linux and macOS, and
   "No such file or directory" or "Permission denied" mapped from .NET's exceptions elsewhere.
3. `DuffCommand` passes the collected files to `DuffCandidateGrouper` and prints each cluster
   with Verification's `ClusterReport`, its header digest taken from the cluster. The splitter
   stays in Verification, unused by the command.

duff 0.5.2's own quirks are kept: a followed symbolic link to a directory is skipped without a
word (`stat_path` returns -1), an invalid `-l` warns even under `-q`, and an unknown file type
prints `duff: This cannot happen` and exits 1.

## Consequences

- A script written for duff on Linux sees the same diagnostics and operand handling.
- `snip duplicates` on macOS prints glibc's diagnostics, not BSD's; recorded here, since no
  pinned binary exists to measure the difference against.
