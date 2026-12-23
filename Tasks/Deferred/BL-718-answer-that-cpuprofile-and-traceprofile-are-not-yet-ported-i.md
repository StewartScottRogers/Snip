---
id: BL-718
title: Answer that --cpuprofile and --traceprofile are not yet ported instead of ignoring them
priority: Low
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerUnportedOptions.cs, Original/Miller/Snip.Miller.UnitTests/MillerUnportedOptionsTests.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerMiscFlags.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerOptions.cs, Original/Miller/Snip.Miller.Options.UnitTests/MillerFlagTableTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-718 — Answer that --cpuprofile and --traceprofile are not yet ported instead of ignoring them

## Goal

snip data --cpuprofile and --traceprofile answer that they are not yet ported, exit 2, as every other main flag snip data does not honour.

## Context

Found by BL-698. `MillerMiscFlags` skips both flags, so `MillerUnportedOptions` never sees them and `snip data --cpuprofile cpu.out -n cat` exits 0 and writes no file. Measured with mlr 6.24.0: as the first flag, `--cpuprofile cpu.out` prints `CPU profile started.` and then `CPU profile finished.` with a `go tool pprof` line, and writes the file; `--traceprofile` writes `trace.out`. Both files describe a running Go program, which snip is not. Measure both flags after another flag too: mlr's help says they must come first.

`help profiling-flags` and `help flag --cpuprofile` ask `MillerUnportedOptions.IsUnportedFlag`, so they follow by themselves (ADR-0269).

## Acceptance criteria

- [ ] `snip data --cpuprofile f -n cat` and `snip data --traceprofile -n cat` answer `snip data: --cpuprofile is not yet ported from Miller.` (or `--traceprofile`), exit 2, pinned in MillerUnportedOptionsTests.
- [ ] `snip data help profiling-flags` stops at `--cpuprofile`, pinned by a unit test.
- [ ] `snip --ai-help` lists both flags as not yet ported.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Options.UnitLibrary,Snip.Miller.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
