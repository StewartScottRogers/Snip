# Snip.Gdu.Scanner.UnitLibrary

Parallel directory scan collecting sizes, apparent sizes and item counts. Part of the gdu port behind `snip disk`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Design (ADR-0043)

- `DirectoryScanner.ScanAsync` checks the roots (`ScanRoots`), walks them (`DirectoryScan`, parallel unless `--sequential`) and adds up the totals afterwards (`DiskUsageTotals`), so both modes give the same tree.
- The tree is `DiskItem`, `DiskFile` and `DiskDirectory`; children are files first, then directories, each in name order, as gdu lists them.
- A tree changes only through `DiskDirectory.Remove`, `ReplaceWithEmptyFile` and `ReplaceWithNewScan` (ADR-0197): the first two adjust the totals above as gdu does after a delete, the last adds the whole tree up again.
- Seams: `IScanFileSystem` (`SystemScanFileSystem` is the real disk; tests use an in-memory fake) and `IScanFilter` (BL-084's filters go in `Filters/`, one file each).
- A listed symbolic link keeps its own text in `DiskFile.SymlinkTarget` (ADR-0156), read through `IScanFileSystem.ReadLinkText`, a default member over `FileSystemInfo.LinkTarget` that fakes override; a root keeps none.
- On Windows `ReadDirectory` lists a junction or mounted volume as a regular file of no bytes, told by its reparse tag (`Windows/MountPoints`, ADR-0219), so the scan never goes through one; `GetEntry` calls a junction a symbolic link, for roots.
- A root link is followed and keeps its own path (`ScanRoots.FollowedEntry`); under `-L` a broken link is left out and reported (`BrokenLink`, ADR-0214). Links are resolved by `FinalLinkTargetPath`, never .NET's `ResolveLinkTarget`.
- Error texts carry Go's wording (`GoErrorText`); each platform's text has its own test.
- On Linux and macOS `SystemScanFileSystem()` reads each entry's `lstat` (ADR-0142): `Unix/LibcFileStatusReader` makes the call (Unix only, excluded from coverage), `Unix/StatLayout` decodes each system's `struct stat` and is unit tested with hand-built buffers. `SystemScanFileSystem(bool)` reads through `System.IO` alone (the ADR-0043 approximation).
- `IgnoredDirectoryPatternFilter` reads `-I`, `-X` and `-G` patterns as Go RE2 (ADR-0154): `Filters/GoRegex/GoRegexTranslation` ports Go's `regexp/syntax` parser, gives Go's error texts (`GoRegexSyntaxException`) and writes an equivalent .NET pattern; classes are code-point range sets (`GoRegexRuneSet`). Unicode scripts (`\p{Greek}`) are BL-305.
