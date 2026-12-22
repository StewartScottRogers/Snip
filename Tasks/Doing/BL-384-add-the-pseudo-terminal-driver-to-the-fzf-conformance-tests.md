---
id: BL-384
title: Add the pseudo-terminal driver to the fzf conformance tests
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-350]
touches: [Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/PtyDriver.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/PtyScript.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/PtyResult.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Interactive/PtyDriverTests.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/Snip.Conformance.Fzf.IntegrationTests.csproj]
requirement: none
created: 2026-12-18
completed:
---
# BL-384 — Add the pseudo-terminal driver to the fzf conformance tests

## Goal

`PtyDriver` runs a program under a pseudo-terminal of a fixed size with a script of timed keys and returns its exit code, its terminal output bytes, its final `ScreenFrame` (through `AnsiScreen`) and what it wrote to standard output, so any test can drive fzf or `snip fuzzy`.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"); the pinned fzf 0.76.0 decides behaviour (ADR-0002). ADR-0161 gives the method, measured with fzf 0.76.0 in WSL Ubuntu: `script -q -e -c "stty rows R cols C -onlcr; TERM=xterm-256color FZF_DEFAULT_OPTS= <program> <args> < input > output" /dev/null`, keys written to `script`'s standard input after fixed waits, `ESC[6n` answered with `ESC[R;CR` so fzf does not wait for its timeout. Standard output of the program goes to a file the driver reads (the pty carries only the screen). Provide: a `PtyScript` of steps (wait for the screen to contain text with a timeout, send bytes, send a named key, wait N ms), a `PtyResult`, the Linux-only guard (return Inconclusive through the harness's `DifferentialOutcome` elsewhere and when `script` is missing), and cleanup of a program that does not exit (kill the process group after the script's timeout). Reference `Snip.Fzf.Terminal.UnitLibrary` (a test project may reference it) for `AnsiScreen`.

## Acceptance criteria

- [ ] `PtyDriverTests` (category Integration, Linux only, Inconclusive elsewhere) drive `cat` and `fzf` (when `SNIP_UPSTREAM_FZF` is set): typed characters appear on the final frame, a key script reaches exit 0 with the selected line in standard output, and a program that never exits is killed within the timeout.
- [ ] `dotnet build Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests -warnaserror` is clean and the project still passes its existing 37 cases.

## Notes

BCL survey: `System.Diagnostics.Process` through the conformance harness's `IProcessRunner` (Conformance/Harness), `System.IO.Pipelines` not needed; the driver runs `script` (util-linux) as a child, feeds it timed keys on its standard input and reads its output; Linux only (ADR-0161), other platforms return Inconclusive.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 6cd630d9 500da526.
