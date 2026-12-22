---
id: BL-383
title: Run the finder when snip fuzzy has no -f: wire Snip.Fzf.Finder into FzfCommand
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-378, BL-379, BL-380, BL-381, BL-382, BL-353, BL-360, BL-361, BL-377, BL-428, BL-472, BL-475, BL-430]
touches: [Original/Fzf/Snip.Fzf.UnitLibrary/FzfCommand.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfFinderMode.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfTerminalInput.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfHelpText.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfAiHelp.cs, Original/Fzf/Snip.Fzf.UnitLibrary/Snip.Fzf.UnitLibrary.csproj, Original/Fzf/Snip.Fzf.UnitTests/FzfFinderModeTests.cs, Original/Fzf/Snip.Fzf.UnitTests/FzfCommandTests.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfFinderSystem.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfFirstCandidates.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfOnDemandTerminal.cs, Original/Fzf/Snip.Fzf.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.UnitTests, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Execution, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderSession.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderLoop.cs, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Finder.UnitTests/Execution/FzfStartReloadTests.cs, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Platform/FzfTerminalFactory.cs, Documentation/Planning/Decisions/ADR-0161-fzf-interactive-finder-is-built-in-parts-over-a-terminal-seam-and-measured-on-a-pseudo-terminal.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-383 — Run the finder when snip fuzzy has no -f: wire Snip.Fzf.Finder into FzfCommand

## Goal

`snip fuzzy` without `-f` runs the interactive finder on the controlling terminal and returns fzf's exit codes; `--listen` and `--listen-unsafe` are refused as ADR-0161 decides; a run with no terminal fails as fzf does.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"); the pinned fzf 0.76.0 decides behaviour (ADR-0002). `FzfCommand.Run` today answers every run without `-f` through `NotYetPorted.Report`. Add `FzfFinderMode`: candidates come from standard input when it is not a terminal (an `FzfStreamSource` over `invocation.Input`), otherwise from `FZF_DEFAULT_COMMAND` run through the shell, otherwise from the walker (BL-360), as fzf's `--help` and `--man` say; the terminal comes from `FzfTerminalFactory` (BL-353) through an injected seam; `--listen`/`--listen-unsafe` exit 2 with a message that says snip never opens a network port (record the exact text in ADR-0161's Consequences); with no terminal available (the Api and MCP hosts, or no controlling terminal) print the message fzf prints and use the exit code fzf returns: measure both on the pinned fzf under `setsid` with standard input a file (ADR-0161 saw `inappropriate ioctl for device` on standard error, exit code not yet pinned) and pin them here. `--tmux`/`--popup`: measure what fzf does outside tmux and match it. Update `FzfHelpText`/`FzfAiHelp` where they say the finder is not ported; `--man` and shell integration stay with BL-159 and BL-160. Add the Finder reference to the csproj.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.UnitTests/FzfFinderModeTests.cs` with an injected terminal seam, source and clock pin: the source chosen for each combination of stdin terminal or not and `FZF_DEFAULT_COMMAND` set or not, the `--listen` refusal text and exit 2, the no-terminal message and exit code, and exit codes 0, 1 and 130 reaching the caller.
- [x] `FzfCommandTests` no longer expects not-yet-ported for a run without `-f`, and `snip fuzzy --help` and `--ai-help` describe the finder as working and name `--listen` as unsupported.
- [x] `dotnet test --filter "TestCategory!=Integration"` is green for the whole solution, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.UnitLibrary` passes every gate.
- [x] `dotnet build Snip.Fzf.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.UnitLibrary` passes every gate.

## Notes

BCL survey: `Console.IsInputRedirected`/`IsOutputRedirected` behind an injected seam as `EzaConsole` does in Snip.Eza; `Environment.GetEnvironmentVariable` through the existing injected reader. Wiring only: no finder logic belongs here.

From BL-379: `FzfFinder.RunAsync` throws `FzfHistoryException` before it takes the terminal when the `--history` file cannot be used: print its message and a line feed on standard error and exit 2.

From BL-381: fzf takes a `start:reload(...)` or `start:reload-sync(...)` out of the bindings before it starts and reads that command in place of the first source (`extractReloadOnStart`, `src/options.go`); the last one counts. The finder runs it as an ordinary reload after the first source has started, so choose it as the source here. `FzfFinderRequest.ErrorOutput` is standard error for `become`.

From BL-487: pass `FzfStandardStreams.OpenOutput()` as the request's `Output`, not a `Console` stream, which makes .NET send `ESC[?1h ESC=` to the terminal off Windows (ADR-0180). `Snip.Console` itself still causes it until BL-498.

Measured on fzf 0.76.0 on 2026-12-22, on Linux (a container; `setsid` and `script`) and Windows (no console, and a hidden console); the results are in ADR-0161 and the tests. `snip fuzzy` was run beside it on both.

`touches` widened; no other task in Doing names an fzf file:
- `start:reload` needs the finder's placeholders and `FZF_*` variables, so `Snip.Fzf.Finder` takes it out of the bindings and reads it first; `FzfFirstCandidates` chooses the other three sources.
- `FzfTerminalFactory.ColourDepth` is public, so the terminal is opened only when the finder shows itself: fzf needs none for `-1` and `-0`.
- ADR-0161 records the `--listen` text, as the Context asks. BL-513 names the Decisions folder but not this file.

Not done as BL-487's note says: the finder writes to memory and the run's own writer prints it. ADR-0185 has since made that writer safe off Windows, and every host then works the same.

`--help` was fzf's text exactly; the criterion asks it to name `--listen` as unsupported, so it has one added line.

Filed: BL-523 (`start:reload` under `-f`), BL-524 (`--no-listen-unsafe`), BL-525 (popups inside tmux).

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: cb8bd408 272c77f9 b5d2dbd9 8c744142.
- 2026-12-22: Doing -> Backlog. Returned from Doing at shift start: no lane held it and no work for it exists anywhere (no uncommitted work, no parked branch, no lane branch ahead of the shift branch).
- 2026-12-22: Backlog -> Doing. Criteria at claim: cb8bd408 272c77f9 b5d2dbd9 8c744142.
- 2026-12-22: Doing -> Done. snip fuzzy without -f runs the finder; whole-solution fast tests, quality gates and the fzf differential tests on Windows pass
