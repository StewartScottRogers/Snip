---
id: BL-669
title: Keep snip disk's config file reader from overflowing the stack on deeply nested YAML
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Options.UnitLibrary/GduYamlReader.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GduYamlFlowReader.cs, Original/Gdu/Snip.Gdu.Options.UnitLibrary/GduYamlDecoder.cs, Original/Gdu/Snip.Gdu.Options.UnitTests/GduYamlDepthTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-669 — Keep snip disk's config file reader from overflowing the stack on deeply nested YAML

## Goal

`snip disk` reads a config file nested as deep as gdu 6.0.0 takes, and gives gdu's error for one nested deeper, without ending in a .NET stack overflow.

## Context

Found while doing BL-657 (ADR-0261). A stack overflow cannot be caught, so a crafted file given to `--config-file` ends the MCP server too. Measured on 2026-12-23 on Windows: `sorting: ` followed by 50,000 `[` ended snip with a stack overflow, where gdu printed `gdu: ignoring the config file: a.yaml: yaml: exceeded max depth of 10000` and carried on; 3,000 block mappings inside each other (`a:`, each one space further in) also overflowed snip, where gdu printed `gdu: b.yaml: ignoring unknown settings: a (line 1)`. The recursion is in `GduYamlReader` and `GduYamlFlowReader`; look at `GduYamlDecoder` too. Miller's YAML scanner has the same limit (`YamlLimitTests`).

## Acceptance criteria

- [ ] A config file of 9,000 flow sequences, and one of 3,000 block mappings, inside each other is read with no stack overflow, each pinned by a unit test that runs on a thread with a 256 KB stack.
- [ ] A config file nested deeper than gdu's limit gives gdu's measured message, in flow and in block style, and the run carries on.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for Snip.Gdu.Options.UnitLibrary.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 7e5bf491 374fdbf5 11259300.
