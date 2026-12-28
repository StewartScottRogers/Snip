# Snip.Gdu.Scanner.UnitLibrary

Parallel directory scan collecting sizes, apparent sizes and item counts. Part of the gdu port behind `snip disk`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Design (ADR-0043)

- `DirectoryScanner.ScanAsync` checks the roots (`ScanRoots`), walks them (`DirectoryScan`, parallel unless `--sequential`) and adds up the totals afterwards (`DiskUsageTotals`), so both modes give the same tree. `ScanAsDirectoriesAsync` checks nothing: a root that is gone is an unreadable directory (the terminal UI, ADR-0315).
- The tree is `DiskItem`, `DiskFile` and `DiskDirectory`; children are files first, then directories, each in name order, as gdu lists them.
- A tree changes only through `DiskDirectory.Remove`, `ReplaceWithEmptyFile` and `ReplaceWithNewScan` (ADR-0197): the first two adjust the totals above as gdu does after a delete, the last adds the whole tree up again.
- No walk over a tree recurses (ADR-0261): .NET ends the process when a stack is full. A tree read from a file sets `ParentPathSeparator`, and `FullPath` is then joined at each call: never ask for it in a loop over every item.
- `ScanFindings` hands the terminal UI a copy of what a running scan has finished (ADR-0560). It relies on a finished subtree not changing until `End`, which the scanner calls before it changes the tree in place: keep any such change after it.
- `ScanTally` counts what a scan finds while it runs, as gdu does for its progress line (ADR-0414); the terminal UI counts for itself in `ScanProgressFilter`.
- `--no-cross` off Windows leaves out a directory on another device than its parent's, and the mounts below a root unless the mount table gives them
  the root's device (ADR-0521). Read the device from the table, never by asking the mount, which may not answer.
- Seams: `IScanFileSystem` (`SystemScanFileSystem` is the real disk; tests use an in-memory fake) and `IScanFilter` (BL-084's filters go in `Filters/`, one file each).
- A listed symbolic link keeps its own text in `DiskFile.SymlinkTarget` (ADR-0156), read through `IScanFileSystem.ReadLinkText`, a default member over `FileSystemInfo.LinkTarget` that fakes override; a root keeps none.
- On Windows `ReadDirectory` lists a junction or mounted volume as a regular file of no bytes, told by its reparse tag (`Windows/MountPoints`, ADR-0219), so the scan never goes through one; `GetEntry` calls a junction a symbolic link, for roots.
- A pipe, socket or device given as a root is a directory that cannot be read (`ScanRoots.FollowedEntry`, from `lstat`; nothing opens it), and `-o` refuses it; a listed one stays a file. `EntryThroughLink` tells what is really there.
- A root link is followed and keeps its own path (`ScanRoots.FollowedEntry`); under `-L` a broken link is left out and reported (`BrokenLink`, ADR-0214). Links are resolved by `FinalLinkTargetPath`, never .NET's `ResolveLinkTarget`; `EvaluatedLinkPath` is Go's `EvalSymlinks` for a path as given (`-o`).
- Error texts carry Go's wording (`GoErrorText`); each platform's text has its own test.
- A path that holds a NUL, or on Windows is only spaces, is no file's (`UnusablePath`): .NET throws for it, and the C library would take what is before the NUL for
  the path. Ask `UnusablePath.ReasonFor` before a path given by the user reaches either; `SystemScanFileSystem` finds nothing there.
- `GetFullPath` follows Go's `filepath.Abs`: off Windows `Unix/UnixWorkingDirectory` keeps the name `PWD` has for the working directory, as
  `os.Getwd` does, and a path that cannot be made absolute raises `AbsolutePathException` with gdu's error text.
- On Windows a file's disk usage is its apparent size unless its attributes say compressed, sparse or online-only (`Windows/WindowsDiskUsage`). Never open a file to size it: that downloads an online-only one.
- On Windows a path keeps its 8.3 short names (ADR-0389): make it absolute with `GetFullPath`, never .NET's `Path.GetFullPath`, and never take an
  entry's path from `FullName`; both give long names. Only `EvaluatedLinkPath` gives long ones, as Go's `EvalSymlinks` does.
- On Linux and macOS `SystemScanFileSystem()` reads each entry's `lstat` (ADR-0142): `Unix/LibcFileStatusReader` makes the call (Unix only, excluded from coverage), `Unix/StatLayout` decodes each system's `struct stat` and is unit tested with hand-built buffers. `SystemScanFileSystem(bool)` reads through `System.IO` alone (the ADR-0043 approximation).
- Off Windows a name is bytes (ADR-0297, ADR-0423): the shared `Snip.UnixPaths`' `PathBytes` holds one that is not UTF-8 as text that gives its bytes back. Never pass a path to a
  .NET file function there unless `PathBytes.HasByteOutsideUtf8` is false: .NET would reach another file. `Unix/UnixScanFiles` turns what
  `LibcDirectoryReader` (Unix only, excluded from coverage) reads into entries, and an entry the system will not describe has a `StatusRefusal`.
- `-X` and `-G` files are read by `GoScannedLines`, line by line with the limit of Go's `bufio.Scanner` (ADR-0365): never read one whole.
- `IgnoredDirectoryPatternFilter` reads `-I`, `-X` and `-G` patterns with the shared `Snip.GoRegex` as gdu's Go 1.27 does (ADR-0154, ADR-0263), with Go's error texts (`GoRegexSyntaxException`).

## Annexed and exclusive sizes (ADR-0264)

- `Annex/AnnexedFileKey` reads a size from a broken, followed link's text alone (`-A` with `-L`); the target is never opened.
- `ExclusiveUsage/TreeUsageSplitting` runs after the walk and the archives, and splits each regular file's disk usage through `ISharedUsageMeter`. `SharedUsageMeter` checks by `lstat` that a path is a regular file before anything opens it.
- `ExtentMapReader` (Linux) and `PrivateSizeReader` (macOS) hold the logic and the kernel's layouts, unit tested with hand-built buffers; `SystemSharedUsageMeter` holds the C library calls (excluded from coverage). Shared extents are compared with gdu on XFS and btrfs by the Linux Integration job; macOS is unmeasured.

## Archives (ADR-0215, ADR-0343)

- `Archives/ArchiveBrowser` runs after the walk when `ScanOptions.BrowseArchives` is set, and puts a `DiskDirectory` in the place of each zip, jar and tar file before the totals are computed. An archive that cannot be read, or not read before `IScanFilter.Stopped`, stays a file.
- `DiskItemFlag.Zip` and `Tar` are the only sign that an item is not on the disk (`IsOfArchive`, `LiesInArchive`): keep them on every directory of an archive (ADR-0346).
- Archives are untrusted: only `ArchiveTree` makes items, within `ArchiveLimits`, and nothing is extracted. A reader refuses with `UnreadableArchiveException`. Keep `TryBrowse_AnyByteChangedOrCutOff_BrowsesOrIsNull` green.
- `ZipCentralDirectory`, `ZipDirectoryEnd`, `ZipExtraFields`, `TarReader`, `TarHeader`, `TarNumber` and `PaxRecords` are translated from Go 1.27.4's `archive/zip` and `archive/tar`, under the BSD 3-Clause licence, confirmed from Go's `LICENSE` at tag go1.27.4: `Copyright 2009 The Go Authors.` Whatever ships this library carries that notice, the three conditions and the disclaimer.
- `CompressedStreams` decompresses bzip2 and xz tar files with the shared `Snip.Decompression` (ADR-0343). An xz file goes through `XzDictionaryCheck` first: gdu's check of its structure, and no dictionary over 64 MiB. `Snip.Gdu.Tui`'s file viewer uses both.
