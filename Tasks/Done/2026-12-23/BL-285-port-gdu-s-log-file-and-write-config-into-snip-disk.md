---
id: BL-285
title: Port gdu's --log-file and --write-config into snip disk
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-088]
touches: [CommandLine/Composition/Snip.Composition.UnitLibrary/CommandCatalogue.cs, CommandLine/Composition/Snip.Composition.UnitTests/AllWithoutSideEffectsTests.cs, Conformance/Gdu/Snip.Conformance.Gdu.IntegrationTests/GduWrittenFileDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0132-gdu-command-wiring-and-the-options-it-does-not-port-yet.md, Documentation/Planning/Decisions/ADR-0213-the-mcp-server-only-reads-no-call-writes-a-file-or-starts-a-program.md, Documentation/Planning/Decisions/ADR-0279-snip-disk-writes-gdus-config-file-and-log-and-says-set-where-gdu-prints-an-address.md, Documentation/Planning/Decisions/README.md, Documentation/Product/Upstreams/Gdu.md, Original/Gdu/Snip.Gdu.Options.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GduCommandLine.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GduCommandLineResult.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GduConfigApplier.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GduConfigField.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GduConfigFileText.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GduConfigLoad.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GduConfigLoader.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GduFlagsNode.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GduFlagsTree.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GduLogText.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GduOptions.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GduRunFacts.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GduSettingKind.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GduSettingValue.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GduYamlDecoder.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GduYamlQuoted.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GduYamlScalarText.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GoLogLine.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GoQuote.cs, Original/Gdu/Snip.Gdu.Options.UnitTests/GduConfigFileTextTests.cs, Original/Gdu/Snip.Gdu.Options.UnitTests/GduConfigLoaderTests.cs, Original/Gdu/Snip.Gdu.Options.UnitTests/GduLogTextTests.cs, Original/Gdu/Snip.Gdu.Options.UnitTests/GduYamlDepthTests.cs, Original/Gdu/Snip.Gdu.Options.UnitTests/GduYamlScalarTextTests.cs, Original/Gdu/Snip.Gdu.Options.UnitTests/GoLogLineTests.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DirectoryScan.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/DirectoryScanner.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/GoErrorText.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/IScanLog.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/ScanOptions.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/ScanRoots.cs, Original/Gdu/Snip.Gdu.Scanner.UnitLibrary/SystemScanFileSystem.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/ScanLogTests.cs, Original/Gdu/Snip.Gdu.Scanner.UnitTests/SystemScanFileSystemTests.cs, Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.UnitLibrary/GduAiHelp.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduConfigWriter.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduDiskRun.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduLogFile.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduScanFilters.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduTruncatedFile.cs, Original/Gdu/Snip.Gdu.UnitLibrary/GduUnportedOptions.cs, Original/Gdu/Snip.Gdu.UnitLibrary/SystemGduConfigFileSystem.cs, Original/Gdu/Snip.Gdu.UnitTests/FakeConfigFileSystem.cs, Original/Gdu/Snip.Gdu.UnitTests/FullDiskStream.cs, Original/Gdu/Snip.Gdu.UnitTests/GduCommandTests.cs, Original/Gdu/Snip.Gdu.UnitTests/GduConfigWriterTests.cs, Original/Gdu/Snip.Gdu.UnitTests/GduLogFileTests.cs, Original/Gdu/Snip.Gdu.UnitTests/GduTruncatedFileTests.cs, Original/Gdu/Snip.Gdu.UnitTests/GduUnportedOptionsTests.cs, Original/Gdu/Snip.Gdu.UnitTests/SystemGduConfigFileSystemTests.cs, Original/Gdu/Snip.Gdu.UnitTests/TemporaryDirectory.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-23
---
# BL-285 — Port gdu's --log-file and --write-config into snip disk

## Goal

snip disk -l FILE writes gdu's log lines there and --write-config writes the config file, as gdu 6.0.0 does.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md); its Go source at tag v6.0.0 may be read, and the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Today snip disk answers this through GduUnportedOptions (ADR-0132, BL-088): remove its line there when it is ported, and list the option in GduAiHelp. runE opens --log-file (O_WRONLY|O_CREATE|O_TRUNC; '-' is standard output; /dev/null is nul on Windows) and logs slog text lines (measured: 'time=... level=INFO msg=runtime-flags ......'); --write-config (cmd/gdu/config.go writeConfig) writes the settings that differ from the defaults (measured: 'non-interactive: true', 'no-progress: true') to the config file and carries on.

## Acceptance criteria

- [x] snip disk -np -l log.txt t creates log.txt with the lines gdu logs, times aside, and prints the listing.
- [x] snip disk -np --write-config --config-file c.yaml t writes the YAML the pinned gdu writes and prints the listing.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- touches widened: the text gdu writes comes from its options, so it is made and tested in the Options library; the log names what the scan leaves out, so the scanner reports it through IScanLog; the MCP server's refusal is in Composition and ADR-0213. No other task in Doing names these files.
- The log's runtime lines hold no Go version, processor count or memory, as was expected: only two memory addresses are Go's own, for which snip prints (set) (ADR-0279).
- Also fixed, found by the comparison: a null in the config file, unchecked cleanup: rules, only the first repeated key reported, escapes in double quotes, --config-file= and an empty path (an empty -i entry or root), which crashed.
- Follow-ups: BL-711 (the log lines not written), BL-710 (the listing ignores the config file's sorting:).

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 9074e581 45eb4d56 96de3cbe.
- 2026-12-23: Doing -> Done. snip disk writes gdu's log and config file; 187 differential tests match the pinned gdu and every quality gate passes.
