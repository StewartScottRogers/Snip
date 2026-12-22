---
id: BL-508
title: Start fzf's programs and write its temporary files through SideEffectGate in Snip.Fzf.Process
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-496, BL-501]
touches: [Original/Fzf/Snip.Fzf.Process.UnitLibrary, Original/Fzf/Snip.Fzf.Process.UnitTests, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop, CommandLine/Composition/Snip.Composition.UnitTests/SideEffects, Hosts/Mcp/Snip.Mcp.UnitTests/SnipToolRefusalTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-508 — Start fzf's programs and write its temporary files through SideEffectGate in Snip.Fzf.Process

## Goal

`SystemProcessRunner` and `SystemTemporaryFileStore` start programs and write files only through `SideEffectGate`, so the finder needs no wrapper to be refused in the MCP server.

## Context

Found by BL-501 (ADR-0187), which could not change `Snip.Fzf.Process` while BL-496 held it. `SideEffectRoutesTests` lists both places as exceptions. `FzfGatedProcesses` and `FzfGatedTemporaryFiles` in `Snip.Fzf.Finder/Loop` ask the gate first, so nothing is open meanwhile; anything else that creates a `SystemProcessRunner` would be. Use `SideEffectGate.ForThisProcess` as `ProcessCommandLauncher` in `Snip.Fd.Exec` does. `SystemTemporaryFileStore.Create` catches IOException and UnauthorizedAccessException, which a refusal is not.

## Acceptance criteria

- [ ] `SystemProcessRunner` starts its child, and `SystemTemporaryFileStore` creates and deletes its files, through `SideEffectGate.ForThisProcess`.
- [ ] Their entries are gone from the exceptions in `SideEffectRoutesTests`, which passes.
- [ ] `FzfGatedProcesses` and `FzfGatedTemporaryFiles` are removed, and `Fuzzy_FindersProcessesAndTemporaryFiles_AreRefused` still passes.
- [ ] The quality gates hold for Snip.Fzf.Process.UnitLibrary and Snip.Fzf.Finder.UnitLibrary.

## Notes

## Log

- 2026-12-22: Created.
