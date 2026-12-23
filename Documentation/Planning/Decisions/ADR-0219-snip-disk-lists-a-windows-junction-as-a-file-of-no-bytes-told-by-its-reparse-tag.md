# ADR-0219 — snip disk lists a Windows junction as a file of no bytes, told by its reparse tag

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-344)

## Context

`snip disk` took a Windows directory junction for a symbolic link: flag `@`, and a target under `--show-symlink-target`.
The pinned `gdu.exe` 6.0.0, measured on 2026-12-22 with an empty `--config-file`, does not:

- `-npa`, with and without `--show-symlink-target`, `-L` or `--sequential`, prints `        0 B junc`, also for a junction
  whose target is missing and for one that holds a `\\?\Volume{...}\` path, as a mounted volume does. A symbolic link
  beside it prints `@       0 B dlink -> <target>`.
- `-o -` writes a junction as a plain file, without `"notreg":true`.
- A junction given as the root is followed: what its target holds is listed.

Go gives a mount point reparse tag (`0xA0000003`) neither its directory nor its symbolic link mode.
`System.IO` cannot tell the two apart: `LinkTarget` is set for both, a symbolic link to a directory can hold the same
absolute path as a junction, and the reparse tag is not public.

## Decision

- **The tag decides.** `Windows/MountPoints` reads it with `FindFirstFileW`, only for an entry that is a directory and a
  reparse point. That call reads the directory holding the entry, so an entry the user may not open is told too.
  It is a system call, not a package, as `lstat` is (ADR-0142).
- **`ReadDirectory` lists a mount point as a regular file of 0 bytes.** It is never a directory, so the scan cannot go
  through it, and never a symbolic link, so `-L` does not follow it and it has no target.
- **`GetEntry` still calls a junction a symbolic link**, since it reads roots, and gdu follows a junction given as a root.

## Consequences

Deletion (ADR-0204) does not use the scanned kind: `ItemDeleter` looks at each entry on the disk when it changes it, where
a junction or mounted volume is a link. Deleting one deletes it alone, and emptying one is refused.
`JunctionDeletionTests` holds both to that on real junctions.
