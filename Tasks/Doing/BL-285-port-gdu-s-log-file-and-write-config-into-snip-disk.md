---
id: BL-285
title: Port gdu's --log-file and --write-config into snip disk
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-088]
touches: [Original/Gdu/Snip.Gdu.UnitLibrary/GduLogFile.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduConfigWriter.cs, Original/Gdu/Snip.Gdu.UnitTests/GduLogFileTests.cs, Original/Gdu/Snip.Gdu.UnitTests/GduConfigWriterTests.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduUnportedOptions.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs]
requirement: none
created: 2026-12-18
completed:
---
# BL-285 — Port gdu's --log-file and --write-config into snip disk

## Goal

snip disk -l FILE writes gdu's log lines there and --write-config writes the config file, as gdu 6.0.0 does.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md); its Go source at tag v6.0.0 may be read, and the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Today snip disk answers this through GduUnportedOptions (ADR-0132, BL-088): remove its line there when it is ported, and list the option in GduAiHelp. runE opens --log-file (O_WRONLY|O_CREATE|O_TRUNC; '-' is standard output; /dev/null is nul on Windows) and logs slog text lines (measured: 'time=... level=INFO msg=runtime-flags ......'); --write-config (cmd/gdu/config.go writeConfig) writes the settings that differ from the defaults (measured: 'non-interactive: true', 'no-progress: true') to the config file and carries on.

## Acceptance criteria

- [ ] snip disk -np -l log.txt t creates log.txt with the lines gdu logs, times aside, and prints the listing.
- [ ] snip disk -np --write-config --config-file c.yaml t writes the YAML the pinned gdu writes and prints the listing.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 9074e581 45eb4d56 96de3cbe.
