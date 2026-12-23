# ADR-0235 — snip disk lists mounted disks as gdu does, and stays interruptible while a mount is silent

- **Status:** Accepted; replaces ADR-0132's answer for `--show-disks`
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-280)

## Context

`gdu -d` prints the mounted disks instead of a listing. gdu's source (MIT, tag v6.0.0: `pkg/device`,
`internal/stdout/stdout.go`) reads the mounts, keeps those that are disks, and asks each for its size with `statfs`.

Measured on 2026-12-22 with the pinned gdu 6.0.0, on Windows and in a Linux container over tmpfs mounts with made-up names:

- On Windows it prints `Error: loading mount points: Only Linux platform is supported for listing devices`, exit 1.
- On Linux it reads `/proc/self/mountinfo`, not `/proc/self/mounts`. A mount that another covers is left out, with those under it. A
  `/snap/` mount is left out too.
- The device column is as wide as the longest name in bytes, at least 7, but padded in characters. An escaped space
  (`\040`) is undone in the mount point only, so a mount point holding a tab ends the run: `no such file or directory`.
- The first mount the system refuses ends the run, exit 1, with no table: `Error: loading mount points: permission denied`.
- The size options and `BLOCK_SIZE` count; directories, `-s`, `-t`, `-x`, `-A` and `--exclusive-size` change nothing. A
  `--db` database is emptied.
- A mount that never answers (a FUSE mount nobody serves) holds gdu up. It was still there 5 seconds after SIGINT and SIGTERM.

## Decision

- `Snip.Gdu.Report/Devices` holds the port. `IMountedDiskReader` is the seam, with one reader each for Linux, macOS and Windows.
- `statfs` comes from the C library. `DriveInfo` is not used: it has another block size and other error texts, and asks more
  than gdu does. Snip asks the mounts gdu asks, once each, in gdu's order.
- Snip waits for a silent mount as long as gdu does, with no time limit of its own: a limit would give other output than gdu.
  Each question runs on its own thread, so a cancelled call of the API or the MCP server returns.
- On macOS gdu runs `/sbin/mount` and reads its output. Snip calls `getfsstat` without waiting instead, so it starts no program,
  which the MCP server would refuse (ADR-0213).
- `-d` at a terminal without `-n` opens gdu's disk screen, which is not yet ported (BL-607): exit 2. On Windows it is the error above.

## Consequences

- Snip and gdu gave the same bytes and exit code on Linux for every command line compared, the errors included, except
  without `/proc`: there .NET cannot start.
- With a silent mount snip waited like gdu, but ended within 0.1 seconds of SIGINT and of SIGTERM.
- **macOS is unmeasured.** Its answer rests on gdu's source, on the structure layouts Snip.Eza already uses for `getfsstat`, and on
  `getfsstat` naming the mounts `/sbin/mount` prints. Unit tests cover the rules and the decoding, not the system calls.
- NFS and ZFS mounts are listed by gdu's source and unit tests; no real one was mounted.
- With `-n` at a terminal gdu colours the table; snip prints it plain until BL-308.
