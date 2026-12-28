---
id: BL-848
title: Take cache for a file in snip view when the working directory has an entry of that name
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary/BatCommand.cs, Original/Bat/Snip.Bat.UnitLibrary/BatSystem.cs, Original/Bat/Snip.Bat.UnitLibrary/BatHelp.cs, Original/Bat/Snip.Bat.UnitLibrary/BatInformationTexts.cs, Original/Bat/Snip.Bat.UnitLibrary/BatAiHelp.cs, Original/Bat/Snip.Bat.UnitLibrary/Wildcards/BatWindowsArguments.cs, Original/Bat/Snip.Bat.UnitTests/BatCommandTests.cs, Original/Bat/Snip.Bat.UnitTests/Wildcards/BatWindowsArgumentsTests.cs, Original/Bat/Snip.Bat.Options.UnitLibrary/BatOptionsParser.cs, Original/Bat/Snip.Bat.Options.UnitTests/BatOptionsParserTests.cs, Conformance/Bat/Snip.Conformance.Bat.IntegrationTests/BatCacheEntryDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Product/Upstreams/Bat.md, Documentation/Planning/Decisions/ADR-0433-snip-view-expands-wildcards-on-windows-as-bat-does-but-never-into-an-option.md]
requirement: none
created: 2026-12-24
completed: 2026-12-27
---
# BL-848 — Take cache for a file in snip view when the working directory has an entry of that name

## Goal

snip view cache prints the entry named cache in the working directory when there is one, as bat 0.27.0 does.

## Context

Found in BL-648 on Windows: with a folder named `cache` in the working directory, bat takes `cache` for a file argument, and snip view runs the subcommand. Measure a file, a folder and `cache --clear` with the pinned bat first, its config and cache directories pointed at a temporary directory.

## Acceptance criteria

- [x] With a file, and with a folder, named cache in the working directory, snip view cache and snip view cache --clear match bat, pinned by unit tests and a differential test.

## Notes

- Measured with bat 0.27.0: with a file or folder named cache (a link's target must exist) there is no cache subcommand at all. cache is a FILE, --clear and --build are unexpected arguments, and --help loses its note on bat cache.
- touches widened: the parser (Options library), the help text, the wildcard expansion (a match named cache no longer gets .\ in front, ADR-0433) and the documents all follow from that. No other task in Doing named them.
- No new ADR: matching bat is not a new decision.

## Log

- 2026-12-24: Created.
- 2026-12-24: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: 62b57930.
- 2026-12-27: Doing -> Done. snip view takes cache for a file, as bat does, where the working directory has an entry of that name
