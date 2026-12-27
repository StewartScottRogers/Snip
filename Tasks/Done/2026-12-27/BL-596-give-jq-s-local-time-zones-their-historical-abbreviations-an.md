---
id: BL-596
title: Give jq's local time zones their historical abbreviations and POSIX TZ strings on Linux and macOS
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-316]
touches: [Original/Jq/Snip.Jq.Builtins.Dates.UnitLibrary, Original/Jq/Snip.Jq.Builtins.Dates.UnitTests, Original/Jq/Snip.Jq.UnitLibrary/JqRun.cs, Original/Jq/Snip.Jq.UnitLibrary/JqSystem.cs, Original/Jq/Snip.Jq.UnitTests/JqCommandTests.cs, Original/Jq/Snip.Jq.UnitTests/JqSystemTests.cs, Conformance/Jq/Snip.Conformance.Jq.IntegrationTests/JqDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions/README.md, Documentation/Planning/Decisions/ADR-0211-jq-date-builtins-answer-as-each-platform-s-own-jq-build.md, Documentation/Planning/Decisions/ADR-0525-snip-json-reads-zone-files-and-tz-strings-for-local-time-on-linux-and-macos.md]
requirement: none
created: 2026-12-22
completed: 2026-12-27
---
# BL-596 — Give jq's local time zones their historical abbreviations and POSIX TZ strings on Linux and macOS

## Goal

On Linux and macOS, `snip json`'s local-time builtins use the zone's abbreviation and offset at the instant itself, and read a POSIX `TZ` string, as jq does.

## Context

Filed by BL-316 (ADR-0211, Known differences). Measured on Linux with the pinned jq-1.8.2: `TZ=America/New_York` and `-3000000000 | strflocaltime("%F %T %z %Z")` gives `1874-12-07 13:43:58 -0456 LMT`, snip `13:43:00 -0457 EST`; `TZ=IST-5:30` and `1425599621` give `05:23:41 +0530 IST`, snip UTC; `TZ=Bogus/Zone` gives `+0000 Bogus`, snip `UTC`. `TimeZoneInfo` holds none of this, so it needs the TZif files and the POSIX rule read by hand. BL-251 needs the same abbreviations for Miller and BL-396 a zone built from `TZ` on Windows: check both first, and put a shared reader in `Shared/` if two ports need it.

## Acceptance criteria

- [x] Unit tests pin the measured Linux answers above, and a zone file's abbreviations before and after a change of its rules.
- [x] A zone .NET can already describe answers as before: the date tests of BL-316 are unchanged and green.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- BL-396's `JqWindowsVariableZone` cannot serve this task: it reads `TZ` by the Windows C runtime's rules, which take any three characters as the name and ignore a POSIX rule (ADR-0230).
- Touches widened: `snip json` has to pass TZDIR and the file reader in (JqRun, JqSystem), plus their tests, the Linux/macOS differential case and the ADRs. No task in Doing names any of them but the shared KnownDifferences.txt.
- Shared reader (BL-251, BL-690): `snip data` answers as Go does and jq as the C library does, so each keeps its own reader (ADR-0525).
- Measured in Linux containers: snip published for linux-x64 and jq-1.8.2 gave 953 pairs of outputs (every zone file of the image and 39 TZ strings), 8 of them different, all from strings without rules or with an unreadable second name (KnownDifferences.txt).
- macOS follows Apple's published localtime.c (public domain) and is not measured; DateBuiltins_OfZoneFilesAndTzStrings_MatchesJqOnLinuxAndMacOS will compare it on the macOS Integration job.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: a64243d8 ca90d4af 45a3a303.
- 2026-12-27: Doing -> Done. snip json's local time on Linux and macOS comes from zone files and TZ strings (ADR-0525); Linux measured against jq, macOS from Apple's source and unmeasured.
