# ADR-0389 — snip disk keeps an 8.3 short name in a path on Windows, as gdu does

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-888)

## Context

Windows can give a file a second name of at most eight characters and three, such as `WORKFO~1` for `work folder`. A path may use either, and
some systems give the temporary or working directory that way. Measured with gdu 6.0.0 (`GduShortPathDifferentialTests`):

- gdu makes a path absolute with Go's `filepath.Abs`: `GetFullPathNameW`, which keeps a short name in the argument, in the middle of a path and in
  the working directory. It prints that path, stores it in an export or a database, and compares `-I`, `-X`, `-G` and `-i` with it.
- Two spellings of one directory are two roots to gdu. It scans both, and does not see that one lies in the other.
- `-o` goes through Go's `EvalSymlinks`, which gives each name as its directory holds it. gdu's messages about `-o` have the long path.
- A stored scan is found only by the path it was stored with.

.NET's `Path.GetFullPath` asks the disk for the long name wherever a path has a `~`, and so do `Environment.CurrentDirectory` and the `FullName` of
a `FileSystemInfo`. No public member leaves the short name. `snip disk` therefore printed long paths, left out nothing for an ignored short path,
and could not read a scan that gdu had stored under one.

## Decision

- **`SystemScanFileSystem.GetFullPath` calls `GetFullPathNameW` itself on Windows** (`Windows/WindowsFullPath`), also for the working directory.
  A path in the `\\?\` form is still taken as it is.
- **An entry's path is the path it was asked for**, and a listed entry's is that of its directory with its name, never `FullName`. Names below
  a root come from listings and are always long.
- **`EvaluatedLinkPath` reads each name with `FindFirstFileW`** (`Windows/HeldDirectoryEntry`), as Go does. Listing the directory for the name, as
  before, does not find a short one.
- **Deleting what a database lists asks for a short name by itself.** `StoredItemCheck` relied on .NET's long names to refuse an item called
  `REPORT~1` once Windows has given that name to another file. It now refuses such an item unless its directory lists that very name. A root may be
  short: it is the path the user gave.
- **`--db` still opens its file by .NET's long path.** Both paths lead to the same file, and gdu's messages have the path as given.

## Consequences

Good: a pattern or path that leaves something out of gdu's listing leaves it out of snip's, and either program reads what the other stored. Bad:
as in gdu, one directory given by both its paths is counted twice, and a scan that an earlier snip stored from a short path was stored under
the long one, so `-r` with the short path no longer finds it; the message names the path that it holds.
