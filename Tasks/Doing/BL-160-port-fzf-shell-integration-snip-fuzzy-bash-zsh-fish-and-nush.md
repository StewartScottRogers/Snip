---
id: BL-160
title: Port fzf shell integration: snip fuzzy --bash, --zsh, --fish and --nushell print fzf scripts
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-079]
touches: [Original/Fzf/Snip.Fzf.UnitLibrary/FzfCommand.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfFilterMode.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfShellScripts.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfAiHelp.cs, Original/Fzf/Snip.Fzf.UnitTests/FzfCommandTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-160 — Port fzf shell integration: snip fuzzy --bash, --zsh, --fish and --nushell print fzf scripts

## Goal

snip fuzzy --bash, --zsh, --fish and --nushell print the same scripts as fzf 0.76.0 with exit 0, instead of reporting not yet ported.

## Context

BL-079 wired filter mode; these answer through NotYetPorted (FzfFilterMode.Handles). Measured: `fzf --bash` prints `### key-bindings.bash ###` and the scripts, exit 0, even with -f. The scripts call `fzf`; decide (ADR) whether snip prints them verbatim as fzf does - matching the upstream bytes is the default. Measure each from the pinned binary.

## Acceptance criteria

- [ ] Each of --bash, --zsh, --fish and --nushell prints the pinned fzf's bytes, exit 0, checked by unit tests.
- [ ] snip --ai-help lists the four options.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Fzf.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: fd1ab1bd d5ca1158 a0de1409.
