# Snip.Gdu.Scanner.UnitLibrary

Parallel directory scan collecting sizes, apparent sizes and item counts. Part of the gdu port behind `snip disk`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Design (ADR-0039)

- `DirectoryScanner.ScanAsync` checks the roots (`ScanRoots`), walks them (`DirectoryScan`, parallel unless `--sequential`) and adds up the totals afterwards (`DiskUsageTotals`), so both modes give the same tree.
- The tree is `DiskItem`, `DiskFile` and `DiskDirectory`; children are files first, then directories, each in name order, as gdu lists them.
- Seams: `IScanFileSystem` (`SystemScanFileSystem` is the real disk; tests use an in-memory fake) and `IScanFilter` (BL-084's filters go in `Filters/`, one file each).
- Error texts carry Go's wording (`GoErrorText`); each platform's text has its own test.
