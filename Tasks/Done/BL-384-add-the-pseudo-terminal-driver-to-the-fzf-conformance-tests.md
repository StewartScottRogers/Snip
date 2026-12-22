---
id: BL-384
title: Add the pseudo-terminal driver to the fzf conformance tests
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-350]
touches: [Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/PtyDriver.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/PtyScript.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/PtyResult.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/PtySession.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/PtyDriverTests.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Snip.Conformance.Fzf.IntegrationTests.csproj]
requirement: none
created: 2026-12-18
completed: 2026-12-21
---
# BL-384 — Add the pseudo-terminal driver to the fzf conformance tests

## Goal

`PtyDriver` runs a program under a pseudo-terminal of a fixed size with a script of timed keys and returns its exit code, its terminal output bytes, its final `ScreenFrame` (through `AnsiScreen`) and what it wrote to standard output, so any test can drive fzf or `snip fuzzy`.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"); the pinned fzf 0.76.0 decides behaviour (ADR-0002). ADR-0161 gives the method, measured with fzf 0.76.0 in WSL Ubuntu: `script -q -e -c "stty rows R cols C -onlcr; TERM=xterm-256color FZF_DEFAULT_OPTS= <program> <args> < input > output" /dev/null`, keys written to `script`'s standard input after fixed waits, `ESC[6n` answered with `ESC[R;CR` so fzf does not wait for its timeout. Standard output of the program goes to a file the driver reads (the pty carries only the screen). Provide: a `PtyScript` of steps (wait for the screen to contain text with a timeout, send bytes, send a named key, wait N ms), a `PtyResult`, the Linux-only guard (return Inconclusive through the harness's `DifferentialOutcome` elsewhere and when `script` is missing), and cleanup of a program that does not exit (kill the process group after the script's timeout). Reference `Snip.Fzf.Terminal.UnitLibrary` (a test project may reference it) for `AnsiScreen`.

## Acceptance criteria

- [x] `PtyDriverTests` (category Integration, Linux only, Inconclusive elsewhere) drive `cat` and `fzf` (when `SNIP_UPSTREAM_FZF` is set): typed characters appear on the final frame, a key script reaches exit 0 with the selected line in standard output, and a program that never exits is killed within the timeout.
- [x] `dotnet build Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests -warnaserror` is clean and the project still passes its existing 37 cases.

## Notes

BCL survey: `System.Diagnostics.Process` through the conformance harness's `IProcessRunner` (Conformance/Harness), `System.IO.Pipelines` not needed; the driver runs `script` (util-linux) as a child, feeds it timed keys on its standard input and reads its output; Linux only (ADR-0161), other platforms return Inconclusive.

- `touches` gained `Interactive/PtySession.cs`: the running program (screen, keys, cursor answers, kill) is a class of its own beside `PtyDriver`, which only builds the command and performs the script. No task in Doing touches it.
- `IProcessRunner` runs a program to its end with all its input up front, so the driver starts `script` with `Process` itself. `DifferentialOutcome` has no inconclusive state, so `PtyDriver.FindUnavailableReason()` gives the reason for `Assert.Inconclusive`, as `FzfDifferentialTests` does.
- fzf leaves its last screen on the alternate screen, uncleared, when it exits; `PtyResult.FinalFrame` is that screen, and `PrimaryFrame` is what the user sees afterwards.
- A child that the program moved to a process group of its own (fzf does this for a preview) is not killed with it.
- The terminal has a fixed size; the resize step BL-386 needs is BL-438, now one of its dependencies.
- Linux tests from Windows: copy the tree into WSL without `bin` and `obj`, install the SDK in a home folder with `dotnet-install.sh`, and with no ICU set `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1` and `DOTNET_SYSTEM_GLOBALIZATION_PREDEFINED_CULTURES_ONLY=false`.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 6cd630d9 500da526.
- 2026-12-21: Doing -> Done. PtyDriver drives cat, sh and fzf 0.76.0 under a pseudo-terminal on Linux: 31 tests pass in WSL Ubuntu (25 idle and 15 loaded runs, no failure), Inconclusive on Windows.
