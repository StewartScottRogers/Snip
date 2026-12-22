---
id: BL-383
title: Run the finder when snip fuzzy has no -f: wire Snip.Fzf.Finder into FzfCommand
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-378, BL-379, BL-380, BL-381, BL-382, BL-353, BL-360, BL-361, BL-377, BL-428, BL-472, BL-475, BL-430]
touches: [Original/Fzf/Snip.Fzf.UnitLibrary/FzfCommand.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfFinderMode.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfTerminalInput.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfHelpText.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfAiHelp.cs, Original/Fzf/Snip.Fzf.UnitLibrary/Snip.Fzf.UnitLibrary.csproj, Original/Fzf/Snip.Fzf.UnitTests/FzfFinderModeTests.cs, Original/Fzf/Snip.Fzf.UnitTests/FzfCommandTests.cs]
requirement: none
created: 2026-12-18
completed:
---
# BL-383 — Run the finder when snip fuzzy has no -f: wire Snip.Fzf.Finder into FzfCommand

## Goal

`snip fuzzy` without `-f` runs the interactive finder on the controlling terminal and returns fzf's exit codes; `--listen` and `--listen-unsafe` are refused as ADR-0161 decides; a run with no terminal fails as fzf does.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"); the pinned fzf 0.76.0 decides behaviour (ADR-0002). `FzfCommand.Run` today answers every run without `-f` through `NotYetPorted.Report`. Add `FzfFinderMode`: candidates come from standard input when it is not a terminal (an `FzfStreamSource` over `invocation.Input`), otherwise from `FZF_DEFAULT_COMMAND` run through the shell, otherwise from the walker (BL-360), as fzf's `--help` and `--man` say; the terminal comes from `FzfTerminalFactory` (BL-353) through an injected seam; `--listen`/`--listen-unsafe` exit 2 with a message that says snip never opens a network port (record the exact text in ADR-0161's Consequences); with no terminal available (the Api and MCP hosts, or no controlling terminal) print the message fzf prints and use the exit code fzf returns: measure both on the pinned fzf under `setsid` with standard input a file (ADR-0161 saw `inappropriate ioctl for device` on standard error, exit code not yet pinned) and pin them here. `--tmux`/`--popup`: measure what fzf does outside tmux and match it. Update `FzfHelpText`/`FzfAiHelp` where they say the finder is not ported; `--man` and shell integration stay with BL-159 and BL-160. Add the Finder reference to the csproj.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.UnitTests/FzfFinderModeTests.cs` with an injected terminal seam, source and clock pin: the source chosen for each combination of stdin terminal or not and `FZF_DEFAULT_COMMAND` set or not, the `--listen` refusal text and exit 2, the no-terminal message and exit code, and exit codes 0, 1 and 130 reaching the caller.
- [ ] `FzfCommandTests` no longer expects not-yet-ported for a run without `-f`, and `snip fuzzy --help` and `--ai-help` describe the finder as working and name `--listen` as unsupported.
- [ ] `dotnet test --filter "TestCategory!=Integration"` is green for the whole solution, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.UnitLibrary` passes every gate.
- [ ] `dotnet build Snip.Fzf.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.UnitLibrary` passes every gate.

## Notes

BCL survey: `Console.IsInputRedirected`/`IsOutputRedirected` behind an injected seam as `EzaConsole` does in Snip.Eza; `Environment.GetEnvironmentVariable` through the existing injected reader. Wiring only: no finder logic belongs here.

From BL-379: `FzfFinder.RunAsync` throws `FzfHistoryException` before it takes the terminal when the `--history` file cannot be used: print its message and a line feed on standard error and exit 2.

From BL-381: fzf takes a `start:reload(...)` or `start:reload-sync(...)` out of the bindings before it starts and reads that command in place of the first source (`extractReloadOnStart`, `src/options.go`); the last one counts. The finder runs it as an ordinary reload after the first source has started, so choose it as the source here. `FzfFinderRequest.ErrorOutput` is standard error for `become`.

From BL-487: pass `FzfStandardStreams.OpenOutput()` as the request's `Output`, not a `Console` stream, which makes .NET send `ESC[?1h ESC=` to the terminal off Windows (ADR-0180). `Snip.Console` itself still causes it until BL-498.

`touches` widened (no task in Doing names these files). The host's permission to take the terminal needs `SnipInvocation.MayUseTerminal` and one line in `Program.cs` (ADR-0185), with tests in the API's and the MCP server's test projects. `start:reload` needs the finder to choose its first source (`FzfStartReload`, `FirstCandidatesAsync`); the `path` scheme needs to know whether the user chose a ranking (`FzfOptions.ChoosesRanking`); opening the terminal no longer enters raw mode, or Ctrl-C would do nothing while `--sync` waits.

`--help` is unchanged: it is fzf's text byte for byte (ADR-0002) and describes the finder, `--listen` included. That `--listen` is refused is in `snip --ai-help` and in the message itself. The criterion's `--help` half is read so.

Every action has its service: `Snip.Fzf.Finder.UnitTests/Coverage/ActionServiceTests` reads each `FzfActionContext.Get<T>` out of the compiled Actions and Finder libraries and asks a finder built as `snip fuzzy` builds it, on Windows and off, and then runs every action name `--bind` accepts in a finder. It failed with `IFzfSuspension` when `FzfSuspendPart` was taken out.

**Linux** (WSL, 2026-12-22, tmux of 60 by 14, `F` the pinned fzf and then `snip fuzzy`; the screens captured after each step, cursor, alternate screen, mouse mode, `stty -g` before and after, standard output, exit code and history file compared). The same in every case: typing, Backspace, Enter; Escape; Ctrl-C; `-m` with Tab; `--preview` with Shift-Down and an item with quotes, `$HOME` and backticks; `execute` that reads the terminal; `execute-silent` with `{} {+}` on that item; `become` with exit code 7; `reload`; `start:reload`; `--history` with Ctrl-P and Ctrl-N; click and wheel; two resizes with a preview; `--height 6 --border`; `--height ~100%`; Ctrl-Z and `fg` with and without `--height`; candidates from a slow pipe; a pipe still open at Enter and at Escape; `FZF_DEFAULT_COMMAND`; the walker and its ranking; SIGTERM, SIGHUP, SIGINT (130); an unusable history file (2); Ctrl-C while `--sync` waits; standard output the terminal; and `setsid -w` with no terminal: `inappropriate ioctl for device`, 2, and `-1 -q beta` prints its match. Only `--listen` differs (2 and the refusal), as decided.

The Linux comparison above was made before the rebase that brought BL-498's standard streams. It has to be repeated: the run after the rebase failed because `Snip.Csvkit.Sqlite.UnitLibrary.dll` was missing from the published folder, cause unknown.

**Crash** (WSL, a test host whose candidate source throws while the finder is shown): full screen and `--height=6` both end with .NET's unhandled exception and 134, with `stty -g`, the main screen, the mouse and the cursor as before.

**Windows** (2026-12-22, hidden pseudo-console, the native `snip.exe`, exit code, standard output and history compared, not the screens): the same as fzf for typing, Escape, Ctrl-C, `-m`, `--preview`, `execute`, `become`, `reload`, `--history`, `--height`, resize, mouse, Ctrl-Z, a slow pipe, the walker and `FZF_DEFAULT_COMMAND`. Console modes were the same before and after for accept, abort, no match, `execute` and `become`. With no console: `The handle is invalid.` and 2; `-1 -q alpha` prints its match.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: cb8bd408 272c77f9 b5d2dbd9 8c744142.
