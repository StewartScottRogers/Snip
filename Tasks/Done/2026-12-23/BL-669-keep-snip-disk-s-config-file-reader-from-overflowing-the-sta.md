---
id: BL-669
title: Keep snip disk's config file reader from overflowing the stack on deeply nested YAML
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Options.UnitLibrary/GduYamlReader.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GduYamlFlowReader.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.Options.UnitTests/GduYamlDepthTests.cs, Documentation/Planning/Decisions/ADR-0266-snip-disk-reads-its-config-file-without-the-stack-and-to-yaml-v3-s-depth.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-669 — Keep snip disk's config file reader from overflowing the stack on deeply nested YAML

## Goal

`snip disk` reads a config file nested as deep as gdu 6.0.0 takes, and gives gdu's error for one nested deeper, without ending in a .NET stack overflow.

## Context

Found while doing BL-657 (ADR-0261). A stack overflow cannot be caught, so a crafted file given to `--config-file` ends the MCP server too. Measured on 2026-12-23 on Windows: `sorting: ` followed by 50,000 `[` ended snip with a stack overflow, where gdu printed `gdu: ignoring the config file: a.yaml: yaml: exceeded max depth of 10000` and carried on; 3,000 block mappings inside each other (`a:`, each one space further in) also overflowed snip, where gdu printed `gdu: b.yaml: ignoring unknown settings: a (line 1)`. The recursion is in `GduYamlReader` and `GduYamlFlowReader`; look at `GduYamlDecoder` too. Miller's YAML scanner has the same limit (`YamlLimitTests`).

## Acceptance criteria

- [x] A config file of 9,000 flow sequences, and one of 3,000 block mappings, inside each other is read with no stack overflow, each pinned by a unit test that runs on a thread with a 256 KB stack.
- [x] A config file nested deeper than gdu's limit gives gdu's measured message, in flow and in block style, and the run carries on.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for Snip.Gdu.Options.UnitLibrary.

## Notes

- `touches`: `GduYamlDecoder.cs` needed no change, as it goes one level deep; the library's `CLAUDE.md`, ADR-0266 and its index row were added.
- Measured with the pinned gdu: 10,000 block and 10,000 flow collections are taken, counted apart, and a sequence aligned with its key is not counted.
- Also fixed: a file cut off inside a flow collection with no line feed at its end (`a: [`) now gives gdu's `line 1`.
- `snip disk` reads `~/.config/gdu/gdu.yaml` or `~/.gdu.yaml` (and `/etc/gdu.yaml` off Windows) without being asked, through the MCP server and the .NET API too, so this needed no option.
- Differences from gdu that stay are outside ADR-0123's subset; BL-684 covers them.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 7e5bf491 374fdbf5 11259300.
- 2026-12-23: Doing -> Done. snip disk reads config files nested as deep as gdu 6.0.0 takes, and ignores deeper ones with gdu's message, without using the stack for depth.
