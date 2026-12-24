---
id: BL-647
title: Read bat's system-wide config file and strip a byte order mark in snip view
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.Options.UnitLibrary, Original/Bat/Snip.Bat.Options.UnitTests, Original/Bat/Snip.Bat.UnitLibrary/BatCommand.cs, Original/Bat/Snip.Bat.UnitLibrary/BatSystem.cs, Original/Bat/Snip.Bat.UnitTests/BatTestSystem.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-647 — Read bat's system-wide config file and strip a byte order mark in snip view

## Goal

snip view reads the options of bat's system-wide config file before those of the user's, as bat 0.27.0 does.

## Context

Found by BL-297. bat reads `C:\ProgramData\bat\config` on Windows and `/etc/bat/config` elsewhere, then the user's config file unless both are the same file, and strips a UTF-8 byte order mark from each (`get_args_from_config_file`, src/bin/bat/config.rs at a1a7917). `BatOptionsParser` reads only the user's. `BatSystem.SystemConfigFile` holds the path; `--diagnostic` already reports the file (ADR-0239). Never write to the real system path in a test or a measurement: BAT_OPTS and --no-config replace both files.

## Acceptance criteria

- [ ] Options of the system file apply, and those of the user's file win over them, pinned by unit tests with a fake reader.
- [ ] A file that both paths name is read once, and a byte order mark is dropped, pinned by unit tests.
- [ ] ADR-0239 no longer says Snip does not read the system file.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: bf85ff6d a2c7e9ae ee503573 8374a2f7.
