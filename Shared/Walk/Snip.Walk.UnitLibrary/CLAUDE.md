# Snip.Walk.UnitLibrary

Directory traversal shared by the file-walking ports: parallel or ordered recursion, depth limits, symbolic links,
the file-system boundary, ignore rules.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

- A port calls `DirectoryWalker.WalkAsync` with `WalkOptions` and its own `IWalkVisitor`. Without
  `WalkOptions.NameOrder` the visitor is called from several threads at once.
- The walk decides which paths are reached. Filters (type, size, pattern) and all output text belong to the port:
  `WalkProblem` and `IgnoreFileError` carry the facts.
- The disk is reached only through `IWalkFileSystem` and Snip.Ignore's `IIgnoreFileSystem`.
- `FileIdentity` needs a native call, because System.IO has no device or inode number: `WindowsFollowedFile` and
  `UnixFollowedFile` (ADR-0014). `UnixFollowedFile` depends on the .NET runtime's internal `FileStatus` layout;
  `DiskWalkFileSystemTests` check it on Linux and macOS, so look there first after a .NET upgrade.
- Behaviour was measured on ripgrep 15.1.0, not the pinned 16.0.0, and not on fd at all. It is provisional
  until the follow-up task "Re-measure Snip.Walk on the pinned ripgrep 16.0.0 and fd 10.5.2" is done.
