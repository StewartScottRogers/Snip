---
id: BL-509
title: Keep the environment variables snip data sets inside its own run
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerProcessEnvironment.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerProcesses.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerSystem.cs, Original/Miller/Snip.Miller.UnitTests, CommandLine/Composition/Snip.Composition.UnitTests/SideEffects/AllowedRoutes.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-509 — Keep the environment variables snip data sets inside its own run

## Goal

An assignment to `ENV` in `snip data`, or `--tz`, changes the variables of that run and of the programs it starts, and no later run in the same process sees it.

## Context

Found by BL-501. `MillerProcessEnvironment.Set` calls `Environment.SetEnvironmentVariable`, as mlr's `os.Setenv` does, but mlr is one process per run. In the MCP server and the .NET API one process serves many runs, side by side: `ENV["RIPGREP_CONFIG_PATH"]="x"` in one `snip_data` call changes later `snip_search` calls, and `TZ` changes other runs. It opens no way to start a program or write a file through MCP (ADR-0187). Keep the changes in the run and hand them to the processes it starts.

## Acceptance criteria

- [ ] A unit test shows that a run that assigns `ENV["X"]` reads it back, and that a second run in the same process does not see it.
- [ ] `system` and `exec` still see the assigned variable, as with the pinned mlr.
- [ ] The entry for `Snip.Miller.MillerProcessEnvironment` is gone from `AllowedRoutes`, and `SideEffectRoutesTests` passes.
- [ ] The quality gates hold for Snip.Miller.UnitLibrary.

## Notes

## Log

- 2026-12-22: Created.
