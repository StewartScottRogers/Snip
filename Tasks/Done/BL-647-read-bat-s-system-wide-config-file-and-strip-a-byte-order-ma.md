---
id: BL-647
title: Read bat's system-wide config file and strip a byte order mark in snip view
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.Options.UnitLibrary, Original/Bat/Snip.Bat.Options.UnitTests, Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests, Conformance/Bat/Snip.Conformance.Bat.IntegrationTests/BatDifferentialTests.cs, CommandLine/Composition/Snip.Composition.UnitTests/SideEffectAudit/SideEffectCatalogue.cs, Documentation/Product/Upstreams/Bat.md, Documentation/Planning/Decisions/ADR-0239-snip-view-describes-its-own-program-and-bundled-notices-and-clears-only-bat-s-three-cache-files.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-647 — Read bat's system-wide config file and strip a byte order mark in snip view

## Goal

snip view reads the options of bat's system-wide config file before those of the user's, as bat 0.27.0 does.

## Context

Found by BL-297. bat reads `C:\ProgramData\bat\config` on Windows and `/etc/bat/config` elsewhere, then the user's config file unless both are the same file, and strips a UTF-8 byte order mark from each (`get_args_from_config_file`, src/bin/bat/config.rs at a1a7917). `BatOptionsParser` reads only the user's. `BatSystem.SystemConfigFile` holds the path; `--diagnostic` already reports the file (ADR-0239). Never write to the real system path in a test or a measurement: BAT_OPTS and --no-config replace both files.

## Acceptance criteria

- [x] Options of the system file apply, and those of the user's file win over them, pinned by unit tests with a fake reader.
- [x] A file that both paths name is read once, and a byte order mark is dropped, pinned by unit tests.
- [x] ADR-0239 no longer says Snip does not read the system file.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

- `touches` widened: the canonical path needs a new file in Snip.Bat.UnitLibrary, its two native functions an entry in SideEffectCatalogue.cs, and the behaviour its place in Bat.md and in a differential test. No other task in Doing named them.
- Measured with the pinned bat 0.27.0 (Linux x64) and a real /etc/bat/config in a container, 62 cases, and compared with snip view. The remaining differences are not from this change: the language list (BL-808 and licences), -n from a config file when piped (BL-772), and BL-818, BL-819 and BL-820.
- The Windows path was not measured: tests use a fake reader, and nothing wrote there.
- Through the MCP server a pager in either config file starts nothing: --pager alone changes nothing, --paging=always is refused with exit 2. Whether that server should read config files at all is BL-817.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: bf85ff6d a2c7e9ae ee503573 8374a2f7.
- 2026-12-23: Doing -> Done. snip view reads bat's config file for every user before the user's own, once when both are one file, without a byte order mark.
