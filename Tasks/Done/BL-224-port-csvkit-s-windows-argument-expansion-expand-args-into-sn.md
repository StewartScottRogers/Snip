---
id: BL-224
title: Port csvkit's Windows argument expansion (_expand_args) into Snip.Csvkit.Arguments
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-143]
touches: [Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/Common/WindowsArgumentExpansion, Original/Csvkit/Snip.Csvkit.Arguments.UnitTests/Common/WindowsArgumentExpansion, Original/Csvkit/Snip.Csvkit.Arguments.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.UnitLibrary/CsvkitCommand.cs, Original/Csvkit/Snip.Csvkit.UnitLibrary/CsvkitAiHelp.cs, Original/Csvkit/Snip.Csvkit.UnitLibrary/CLAUDE.md, Original/Csvkit/Snip.Csvkit.UnitTests/CsvkitCommandTests.cs, Documentation/Product/Upstreams/Csvkit.md, Documentation/Planning/Decisions/ADR-0175-snip-csv-expands-arguments-on-windows-once-before-the-tool-runs.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-17
completed: 2026-12-22
---
# BL-224 — Port csvkit's Windows argument expansion (_expand_args) into Snip.Csvkit.Arguments


## Goal

On Windows, every csvkit tool expands its arguments as csvkit 2.2.0's `_expand_args` does before parsing: `~`, environment variables and recursive globs, keeping an argument that matches nothing.

## Context

csvkit/cli.py lines 83-84 and 593-611 (`CSVKitUtility.__init__` calls `_expand_args` when `os.name == 'nt'`): for each argument, `os.path.expanduser`, `os.path.expandvars` (ntpath: `$var`, `${var}`, `%var%`, `'...'` left literal), then `glob(arg, recursive=True)` (CPython 3.14 `Lib/glob.py`: `*`, `?`, `[...]`, `**`, hidden names matched only by a pattern starting with `.`), replaced by the matches or kept as given; a `re.error` counts as no match. Left out of BL-143 because it needs Python's glob ported over a file-system seam; see ADR-0083. Oracle and licences: ADR-0066, ADR-0077 (CPython 3.14.11, PSF). Lands beside BL-143's `Common/` code in its own `Common/WindowsArgumentExpansion` folders, with the file system behind a seam so unit tests use a fake.

## Acceptance criteria

- [x] Unit tests pin `expanduser`, ntpath `expandvars` (each form, quoted text left alone, unset variables kept) and the glob match and no-match cases, through a fake file system.
- [x] Expansion runs only when the platform is Windows (a parameter, so both answers are unit tested).
- [x] Snip.Csvkit.Arguments.UnitLibrary meets the coverage and complexity gates.

## Notes

- 2026-12-21: `touches` widened to `CsvkitCommand.cs`, its tests and the documents that describe the expansion: nothing would call it otherwise, and `CsvkitCommand` is the one place every tool passes through. No task in Doing holds them.
- 2026-12-22: `snip csv` now expands arguments on Windows, once in `CsvkitCommand` (ADR-0175), through all three hosts. 3.14.11's `fnmatch` never produces an invalid expression, so `re.error` has no counterpart. Unit tests also ran on Linux (SDK container): 439 passed. Follow-ups: BL-464 (csvstack `--filenames` with backslash paths) and BL-465 (an unmatched wildcard ends in an unhandled `IOException`, as it did before).

## Log

- 2026-12-17: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 7ee5dceb 01341b3e a7d6ebd3.
- 2026-12-22: Doing -> Done. snip csv expands ~, environment variables and wildcards in every argument on Windows, as csvkit does
