# Snip.Walk.UnitLibrary

Directory traversal shared by the file-walking ports: parallel or ordered recursion, depth limits, symbolic links,
the file-system boundary, ignore rules.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

- A port calls `DirectoryWalker.WalkAsync` with `WalkOptions` and its own `IWalkVisitor`. Without
  `WalkOptions.NameOrder` the visitor is called from several threads at once.
- The walk decides which paths are reached. Filters (type, size, pattern) and all output text belong to the port:
  `WalkProblem` and `IgnoreFileError` carry the facts.
- The disk is reached only through `IWalkFileSystem` and Snip.Ignore's `IIgnoreFileSystem`.
- On Windows a name that ends in a dot or a space opens another file by its plain path. A port of a Rust program creates
  `DiskWalkFileSystem(listsAsRust: true)` (ADR-0397). fd opens a walked entry by `ListedPath.OfEntry(entry.FullPath)`; ripgrep opens its plain
  path and takes only the length that way. Give `IgnoreDirectory.OpenRoot` a root as `ListedPath.OfIgnoreRoot` writes it. A search root named
  on the command line is opened by its plain path.
- `FileIdentity` needs a native call, because System.IO has no device or inode number: `WindowsFollowedFile` and
  `UnixFollowedFile` (ADR-0014). `UnixFollowedFile` depends on the .NET runtime's internal `FileStatus` layout;
  `DiskWalkFileSystemTests` check it on Linux and macOS, so look there first after a .NET upgrade.
- Behaviour was measured on the pinned ripgrep 16.0.0 and fd 10.5.2 for Windows (ADR-0014). The two differ in one
  rule: fd reports a link it cannot follow even when an ignore rule or hiddenness skips it, ripgrep does not. A port
  of fd that follows links sets `WalkOptions.ReportIgnoredLinksNotFollowed`.
- `ShownPath.Join` writes a path below a root as the user reads it, and `ListedPath.FromWorkingDirectory` finds the folder a root names. On
  Windows `Z:` is a drive's current folder, not its root: use these two, not `Path.Join` and `Path.GetFullPath`, so that both name one file.
