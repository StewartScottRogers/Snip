# ADR-0521 — snip disk -x leaves out directories on another device, and keeps mounts of the root's own

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-711)

## Context

gdu 6.0.0 (MIT, tag v6.0.0: `internal/common/filesystem.go`, `pkg/device/dev.go`) does two things under `-x` off Windows. It
leaves out the mounts below each path whose device in `/proc/self/mountinfo` is not the path's own, and it leaves out every
directory whose device differs from its parent's. snip left out every mount below the path, and asked no directory.

Measured on 2026-12-27 with the pinned gdu 6.0.0 in a Linux container:

- On btrfs, subvolumes and snapshots that are no mounts are left out, each logged `directory ignored, on another filesystem`,
  after any path, pattern or hidden filter has had its say. A scanned root is never left out.
- On btrfs a directory bound below the path is left out too: the mount table names another device than `stat` does.
- On tmpfs a directory bound below the path is scanned and counted.

## Decision

- `DirectoryScan` compares the device of each directory with its parent's where both are known; on Windows none is, as in gdu.
- `ScanRoots.MountPointsBelow` leaves a mount out of its answer only when the mount table gives it the root's device. The table
  is read (`IScanFileSystem.GetMountedDeviceNumbers`), so a mount that never answers is not asked anything.
- A disk chosen from `--show-disks` asks each directory too (`ScanOptions.LeaveOutOtherDevices`).
