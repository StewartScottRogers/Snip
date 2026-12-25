---
id: BL-741
title: End snip fuzzy when it is started with SIGCHLD ignored
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Shared/ProgramStart/Snip.ProgramStart.UnitLibrary/ChildExitSignal.cs, Shared/ProgramStart/Snip.ProgramStart.UnitLibrary/CLAUDE.md, Hosts/Snip/Snip.Console/Program.cs, Hosts/Snip/Snip.Console/Snip.Console.csproj, Hosts/Mcp/Snip.Mcp/Program.cs, Hosts/Mcp/Snip.Mcp/Snip.Mcp.csproj, Hosts/Mcp/Snip.Mcp.IntegrationTests, Conformance/Harness/Snip.Conformance.IntegrationTests/ChildExitSignalTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive, CommandLine/Composition/Snip.Composition.UnitTests/SideEffectAudit/AllowedSideEffects.cs, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-741 — End snip fuzzy when it is started with SIGCHLD ignored

## Goal

`snip fuzzy` works when the program that starts it ignores `SIGCHLD`, as fzf does.

## Context

Measured on Linux on 2026-12-23 (BL-496): after `trap "" CHLD`, `seq 3 | snip fuzzy` does not end on Escape and its preview never starts; the pinned fzf 0.76.0 works. The cause was not looked for. A guess: the finder waits for `stty` (`UnixCommand.cs`), which the system has reaped. `dotnet vstest` itself also hangs in that state, so test through the `snip` executable.

## Acceptance criteria

- [x] On Linux, `seq 3 | snip fuzzy` started with `SIGCHLD` ignored draws its list and ends with exit code 130 on Escape, as the pinned fzf does; the measurement is noted here.
- [x] `Measure-CodeQuality.ps1` passes every gate for the changed libraries.

## Notes

- 2026-12-24 (BL-928): Raised from Low to Normal, because it meets the rule of ADR-0395: it is a hang.
- Cause, measured on Linux: with `SIGCHLD` ignored the system reaps children itself, .NET installs no handler for the signal, and `Process.WaitForExit` never ends. The finder hung at its first child, before its first screen. It is not in `Shared/TerminalDevices`: every place that waits with `Process` had it, `snip-mcp` too. The table of all places is in ADR-0417.
- Fix: `ChildExitSignal.StopIgnoring`, the first line of `Main` in `snip` and `snip-mcp`. So `touches` moved from `Shared/TerminalDevices`, which is unchanged, to the hosts and `Shared/ProgramStart`; no other task in Doing names these files, except `KnownDifferences.txt` and the ADR index, which are shared lists.
- Measured with the fix, signal ignored, on a pseudo-terminal: `seq 3 | snip fuzzy` draws its list and exits 130 on Escape, as fzf 0.76.0 does; also with a preview, `execute`, `reload` and `FZF_DEFAULT_COMMAND`; Enter exits 0. The programs both start see `SIGCHLD` with its default setting. `snip disk`'s terminal UI, its shell key and `snip view`'s pager work, and `snip-mcp` answers.
- `trap "" CHLD` in dash does not ignore the signal; bash does.
- `AllowedSideEffects.cs` lists the call of `signal`, which only `Main` reaches, because its test (ADR-0327) names every native call it does not know.
- Filed: BL-950 (the same hang through the .NET API). Noted in `KnownDifferences.txt`: two lines.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-24: Deferred -> Backlog. Meets the rule of ADR-0395, so Normal; see Notes (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: 31313612 6f19691f.
- 2026-12-24: Doing -> Done. snip fuzzy, and every other command and snip-mcp, see the programs they start end when they are started with SIGCHLD ignored.
