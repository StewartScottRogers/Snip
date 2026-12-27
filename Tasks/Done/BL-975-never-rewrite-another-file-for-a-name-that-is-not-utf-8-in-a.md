---
id: BL-975
title: Never rewrite another file for a name that is not UTF-8 in a --files list or -s argument file of snip data
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary, Original/Miller/Snip.Miller.Options.UnitLibrary, Original/Miller/Snip.Miller.UnitTests, Original/Miller/Snip.Miller.Options.UnitTests]
requirement: none
created: 2026-12-26
completed: 2026-12-26
---
# BL-975 — Never rewrite another file for a name that is not UTF-8 in a --files list or -s argument file of snip data

## Goal

On Linux and macOS `snip data` never reads or rewrites another file than the one a `--files` list or `-s` argument file names.

## Context

Measured on Linux in BL-967, with `d/bad` + `FF` (`a=1`) beside `d/bad` + U+FFFD (`a=2`) and a file `list` holding the first name: `snip data -I --files list put '$b=9'` rewrites the second file and leaves the first. The list is read as text. The check of ADR-0468 looks only at arguments and the working folder. `-s` files (`MillerArgumentFile`) are read the same way; not measured. `Shared/UnixPaths` reads and opens by bytes (ADR-0423).

## Acceptance criteria

- [x] A test on Linux pins that `--files` with a name that is not UTF-8 neither reads nor writes the file named with U+FFFD: the named file is used, or the command says why not and exits with an error.
- [x] The same is pinned for a name in an `-s` argument file.
- [x] A real U+FFFD in such a list still works.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- Snip refuses such a name rather than opening it by its bytes (ADR-0481). The same check covers every file operation of `MillerDiskFiles` and every program started, so names from `.mlrrc`, program files and records are covered too.
- Measured on Linux in a container with both files on disk: `--files` (also `-I`), `-s`, `.mlrrc`, `tee > $f`, `system`, `exec` and `--prepipex` leave both files as they were; a real U+FFFD is rewritten.

## Log

- 2026-12-26: Created.
- 2026-12-26: Backlog -> Doing. Criteria at claim: c248ce73 78a6084b e2f41ac0 45a3a303.
- 2026-12-26: Doing -> Done. snip data refuses a name or command that is not UTF-8, read from a file or record (ADR-0481)
