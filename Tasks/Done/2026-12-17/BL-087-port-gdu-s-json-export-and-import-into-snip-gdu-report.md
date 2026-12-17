---
id: BL-087
title: Port gdu's JSON export and import into Snip.Gdu.Report
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-083, BL-086]
touches: [Original/Gdu/Snip.Gdu.Report.UnitLibrary/Json, Original/Gdu/Snip.Gdu.Report.UnitTests/Json, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/Snip.Gdu.Scanner.UnitLibrary.csproj]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-087 — Port gdu's JSON export and import into Snip.Gdu.Report

## Goal

Snip.Gdu.Report writes and reads gdu 6.0.0's JSON export format (-o, -f, --output-attrs) byte for byte.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md, BL-022), so its Go source at tag v6.0.0 may be read and translated; the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is gdu's non-interactive mode (Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md). Translate report/export.go and report/import.go at the tag, with System.Text.Json. Code in Snip.Gdu.Report.UnitLibrary/Json, tests in Snip.Gdu.Report.UnitTests/Json. Format (Gdu.md, JSON export and import): [1,2,{"progname":"gdu","progver":"v6.0.0","timestamp":N}, then the root object with gdu_asize/gdu_dsize, items, mtime and its children; files have asize/dsize/mtime; each item on its own line. --output-attrs name,asize,dsize,shsize,items,mtime,notreg,ino,dev selects attributes. Take the timestamp from an injected TimeProvider. Import rebuilds Snip.Gdu.Scanner's tree; an unreadable file is Error: opening input file: open <file>: <OS text>.

## Acceptance criteria

- [x] Exporting fixture t/c gives Gdu.md's measured JSON with the timestamp and mtimes injected, and --output-attrs name,asize gives the measured reduced form.
- [x] Importing an export gives the same tree back, and a malformed or missing file gives gdu's error message, pinned by unit tests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Gdu.Report.UnitLibrary passes every gate.

## Notes

- Measured with the pinned gdu 6.0.0 (Windows): `-o -` of fixture t and t/c, `--output-attrs` (empty selects all, names trimmed, `""`/`ASIZE`/`bogus` give `unknown JSON output attribute "x"`), and `-f` of a missing file, a missing directory, a directory (`read e: Incorrect function.`), and twenty-odd malformed exports (Go json syntax messages, decode.go's structural ones, name checks). Every measured message is pinned in Snip.Gdu.Report.UnitTests/Json.
- Translated encode.go, export.go (exportDir) and decode.go at v6.0.0; gdu's json errors are Go's, so the reader is hand-built (`GoJsonParser`) rather than System.Text.Json - recorded in ADR-0072.
- Import builds the scanner's own DiskDirectory/DiskFile through its internal setters: added `InternalsVisibleTo Snip.Gdu.Report.UnitLibrary` to Snip.Gdu.Scanner.UnitLibrary.csproj and that file to `touches` (no Doing task on origin/work/dark-factory names it).
- Defaults taken: an imported root is named by its full path, as the scanner names a root; a backslash in a name is refused only on Windows (measured there only); a timestamp/mtime outside years 1-9999 reads as the zero time; error paths turn `/` into a backslash on Windows but do not reproduce Go's filepath.Clean of `..`.
- Error messages come without gdu's `Error: ` prefix; the command hub (BL-088) prints the prefix and exits 1.
- Left out and filed as BL-166: `shsize` and a directory's `dev` (the scanner keeps neither; both 0 on Windows). `--top`/`--depth`/`-s` export shapes (export.go topDir/limitDirByDepth) build on Snip.Gdu.Analysis and belong to the wiring task BL-088.
- Criteria checked: export of t and t/c and `name,asize` equal the measured bytes (timestamps from FixedTimeProvider, fixture mtimes); import of the t export gives the scanned tree back and re-exports byte for byte; dotnet build clean, fast tests green (Snip.Gdu.Report.UnitTests 219 passed), Measure-CodeQuality -Library Snip.Gdu.Report.UnitLibrary: 0 failing members. Platform-neutral: the tests use '/' in-memory paths, pass `windows` explicitly, and the temp-file tests expect both platforms' texts by flag.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 965b96e7 8e8f3401 f1dc1670.
- 2026-12-17: Doing -> Done. Snip.Gdu.Report writes gdu 6.0.0's JSON export (-o, --output-attrs) and reads it back (-f) with gdu's bytes and error messages
