---
id: BL-059
title: Port ripgrep's file type table (-t, -T, --type-add, --type-clear, --type-list) into Snip.Ripgrep.Options
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.Options.UnitLibrary/FileTypes, Original/Ripgrep/Snip.Ripgrep.Options.UnitTests/FileTypes, Original/Ripgrep/Snip.Ripgrep.Options.UnitLibrary/Snip.Ripgrep.Options.UnitLibrary.csproj, Original/Ripgrep/Snip.Ripgrep.Options.UnitTests/Snip.Ripgrep.Options.UnitTests.csproj]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-059 — Port ripgrep's file type table (-t, -T, --type-add, --type-clear, --type-list) into Snip.Ripgrep.Options

## Goal

Snip.Ripgrep.Options holds ripgrep 16.0.0's built-in file type table, applies -t, -T, --type-add and --type-clear, and formats --type-list exactly as rg does.

## Context

Measured in Documentation/Product/Upstreams/Ripgrep.md: `rg --type-list` prints 231 lines, `ada: *.adb, *.ads` first; `-t nosuchtype` prints `rg: unrecognized file type: nosuchtype`, exit 2. ripgrep's table is the ignore crate's default_types.rs (MIT). Keep the code in the FileTypes subfolders so BL-058 runs in parallel.

## Acceptance criteria

- [x] A unit test compares the --type-list text Snip produces with the 231 lines of rg 16.0.0's `rg --no-config --type-list`, captured into a test fixture file.
- [x] Unit tests cover --type-add (including `include:`), --type-clear, -t and -T selecting and rejecting paths, and the unrecognized-type error text.
- [x] The library meets the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30 (Measure-CodeQuality.ps1).

## Notes

- Built: `FileTypes/FileTypeTable` (built-in table, `Clear`, `Add` incl. `include:`, `Select`/`Negate` incl. `all`, `FormatTypeList`, `Build`), `FileTypeMatcher.Judge` (last matching selection wins, file name only, directories never judged; `-t` given and nothing matched rejects), `FileTypeVerdict`, `FileTypeException` (rg's message without the `rg: ` prefix; exit 2 is for the command wiring), `FileTypeGlobErrorText`.
- Measured with rg 16.0.0 (pinned): 231-line `--type-list` (captured to `Snip.Ripgrep.Options.UnitTests/FileTypes/RgTypeList.txt`, LF); globs listed sorted and not deduplicated; `--type-clear` removes the type (a later `-t` of it is unrecognized), clearing an unknown type is a no-op; type names are Unicode letters and numbers only (`fé` ok; `Foo_1`, `f-o`, `all` invalid); `include:` of an unknown type, empty parts and other shapes give `invalid definition (format is type:glob, e.g., html:*.html)`; a bad glob errors only for a selected type, as `error parsing glob '<glob>': <globset kind text>` (four kinds measured; `dangling '\'` is from globset's source, reachable only off Windows).
- Decisions (all match upstream, so no ADR): the built-in table is generated from the measured `--type-list`, so each type's globs are in sorted order (matching does not depend on it); type globs compile with literal separator on and backslash escapes off on Windows, as globset's defaults on each platform; the file name is the last path component with trailing separators trimmed, none for an empty path, `.` or `..`.
- Touches widened to the library and test project files: the library needs a reference to `Shared/Globset`, and the tests copy the fixture to output. No task in Doing on origin/work/dark-factory names them (BL-058 holds only the Flags subfolders).
- Measure-CodeQuality: Snip.Ripgrep.Options.UnitLibrary 100% line, 100% branch, worst CRAP 10, 0 failing members. Solution build clean; fast tests green (Options: 52 tests).

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 7ca90557 9ccd73c4 5970ef41.
- 2026-12-17: Doing -> Done. Snip.Ripgrep.Options holds rg 16.0.0's file type table, applies -t/-T/--type-add/--type-clear and prints --type-list byte for byte
