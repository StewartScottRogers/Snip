---
id: BL-514
title: Install and update the .NET 10 SDK and packages in hrdrClaudeNative.cmd
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [hrdrClaudeNative.cmd]
lane: no
requirement: none
created: 2026-12-22
completed: 2026-12-22
---
# BL-514 — Install and update the .NET 10 SDK and packages in hrdrClaudeNative.cmd

## Goal

Running `hrdrClaudeNative.cmd` leaves a Windows machine able to build Snip: the .NET 10 SDK installed and current, the NuGet packages restored.

## Context

The launcher sets up git, Node.js, Claude Code, ByteRover and herdr but not .NET, so a machine with only another SDK cannot build the repository. Stewart approved this design on 2026-12-22. Out of scope: `hrdrClaudeNative.sh`, the sandboxed launchers and Visual Studio's C++ tools (needed only to publish native AOT).

## Acceptance criteria

- [x] With no .NET 10 SDK the step installs one through winget, beside other versions; with one, it updates it.
- [x] The step checks that `dotnet --version` in the repository satisfies `global.json`, then restores the NuGet packages.
- [x] It skips a checkout whose `global.json` does not ask for .NET 10, and a failure only warns.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Interactive session Criteria at claim: 90fde870 4c4d3815 3b08eea3.
- 2026-12-22: Doing -> Done. The step was run on its own: skip, no winget, a real install of SDK 10.0.405, and a run with no update. An actual upgrade and the whole launcher were not run.
