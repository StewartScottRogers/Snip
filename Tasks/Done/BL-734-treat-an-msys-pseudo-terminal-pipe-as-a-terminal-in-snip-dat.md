---
id: BL-734
title: Treat an MSYS pseudo-terminal pipe as a terminal in snip data
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-709]
touches: [Shared/StandardStreams, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Original/Miller/Snip.Miller.UnitLibrary/MillerSystem.cs, Original/Miller/Snip.Miller.UnitTests/MillerTerminalOutputTests.cs, Documentation/Planning/Decisions/ADR-0298-snip-data-takes-the-pipe-of-an-msys-terminal-for-a-terminal-by-its-name.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-734 — Treat an MSYS pseudo-terminal pipe as a terminal in snip data

## Goal

`snip data` shows control characters in names and values as text in a Git Bash window that gives programs a pipe, as mlr 6.24.0 does.

## Context

Found in BL-709. A security gap. mintty gives a Windows program a console through ConPTY, where snip is right, but with `MSYS=disable_pcon`, or an MSYS2 or Git too old for ConPTY, standard output is a named pipe. mlr asks go-isatty's `IsCygwinTerminal`, which knows the pipe by its name (`\msys-<hex>-pty<n>-to-master`, or `cygwin-`).

Measured in mintty with `MSYS=disable_pcon` on `a=x<ESC>]0;owned<BEL>y`: mlr writes `x^[]0;owned^Gy` as text; snip sends the bytes and the title changes.

`Console.IsOutputRedirected` is true there, and `Snip.Console` gives the run a `StreamWriter` over `DescriptorStream`, not `Console.Out`, so `MillerSystem.IsProcessTerminal` cannot tell. The name needs `GetFileInformationByHandleEx`, which belongs in `Snip.StandardStreams`, a shared layer: a question such as "is this writer the process's own output, and is that an MSYS terminal?". The .NET API and the MCP server must stay "never a terminal".

## Acceptance criteria

- [x] Unit tests pin which pipe names are an MSYS or Cygwin terminal and which are not.
- [x] The measurement above, repeated in mintty with `MSYS=disable_pcon`, gives mlr's bytes; the result is under Notes.
- [x] The BL-725 line is gone from `KnownDifferences.txt`.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- `touches`: the tests of `IsProcessTerminal` are in `MillerTerminalOutputTests.cs`, not `MillerSystemTests.cs`; ADR-0298 and its index row added. No other task in Doing names them.
- The names: mlr 6.24.0 was run into 28 pipes, each with a name of its own, and `WindowsPipeNameTests` pins its answers. snip gave the same 28 answers in four full runs, the last on the final code. In an earlier run, the first since the build, its first pipe had not finished after the probe's 20 seconds; 150 more runs, three at a time, all finished within 2.5 seconds, so the cause is not known.
- Measured in mintty with `MSYS=disable_pcon` on `a=x<ESC>]0;owned<BEL>y`, from mintty's own log: mlr and snip both write `a=x^[]0;owned^Gy` as text, and `"x\u001b]0;owned\u0007y"` with `--ojson`. With `--pass-terminal-escapes`, into `cat` and into a file both write the bytes as they are.
- Windows holds the question for a pipe's name back while a read waits on the same open pipe (measured), so snip gives up after five seconds and takes it for a pipe. A write waits in the same way, so `Snip.Console` would already wait when it opens its output.
- The criterion about `KnownDifferences.txt` says BL-725, but no line there named BL-725. The line about this difference named BL-734; that one was removed.
- The other commands still take such a window for a pipe: BL-738.
- Checks: Test-Affected passed (16 test projects), Measure-CodeQuality found 0 failing members in both libraries, and the Miller differential tests gave 1,553 passed and 2 skipped.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: fb419388 a2242bb8 807c522e 45a3a303.
- 2026-12-23: Doing -> Done. In a Git Bash window without ConPTY, snip data writes control characters in names and values as text, as mlr does.
