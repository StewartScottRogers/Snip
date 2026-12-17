---
id: BL-028
title: Carry environment variables and terminal detection in SnipInvocation
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [CommandLine/Abstractions/Snip.Command.Abstractions.UnitLibrary/SnipInvocation.cs, CommandLine/Abstractions/Snip.Command.Abstractions.UnitTests/SnipInvocationTests.cs, Hosts/Snip/Snip.Console, Hosts/Snip/Snip.Console.UnitTests, Hosts/Api/Snip.Api.UnitLibrary/SnipClient.cs, Hosts/Api/Snip.Api.UnitTests]
requirement: none
created: 2026-12-16
completed:
---
# BL-028 — Carry environment variables and terminal detection in SnipInvocation

## Goal

A command can read environment variables and ask whether standard output is a terminal through its SnipInvocation, so it can call `ColorDecision.ShouldColor` (Snip.Output) without reading the process itself.

## Context

Found in BL-005. `SnipInvocation` carries only arguments, streams and cancellation. `ColorDecision.ShouldColor` takes a `Func<string, string?>` environment reader and an is-terminal flag. Add both as init properties with safe defaults (no variable set, not a terminal) so existing callers still compile. Snip.Console fills them from the process; Snip.Api keeps the defaults.

## Acceptance criteria

- [ ] `SnipInvocation` exposes an environment variable reader and whether standard output is a terminal; `SnipInvocationTests` pins the defaults.
- [ ] `snip` passes the process environment and `Console.IsOutputRedirected` through; a `SnipClient` run sees no environment variable and no terminal, each pinned by a unit test.
- [ ] Measure-CodeQuality.ps1 passes for the changed libraries.

## Notes

## Log

- 2026-12-16: Created.
