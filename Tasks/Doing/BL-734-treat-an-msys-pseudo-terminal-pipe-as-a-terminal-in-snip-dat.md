---
id: BL-734
title: Treat an MSYS pseudo-terminal pipe as a terminal in snip data
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-709]
touches: [Shared/StandardStreams, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Original/Miller/Snip.Miller.UnitLibrary/MillerSystem.cs, Original/Miller/Snip.Miller.UnitTests/MillerSystemTests.cs]
requirement: none
created: 2026-12-23
completed:
---
# BL-734 — Treat an MSYS pseudo-terminal pipe as a terminal in snip data

## Goal

`snip data` shows control characters in names and values as text in a Git Bash window that gives programs a pipe, as mlr 6.24.0 does.

## Context

Found in BL-709. A security gap. mintty gives a Windows program a console through ConPTY, where snip is right, but with `MSYS=disable_pcon`, or an MSYS2 or Git too old for ConPTY, standard output is a named pipe. mlr asks go-isatty's `IsCygwinTerminal`, which knows the pipe by its name (`\msys-<hex>-pty<n>-to-master`, or `cygwin-`).

Measured in mintty with `MSYS=disable_pcon` on `a=x<ESC>]0;owned<BEL>y`: mlr writes `x^[]0;owned^Gy` as text; snip sends the bytes and the title changes.

`Console.IsOutputRedirected` is true there, and `Snip.Console` gives the run a `StreamWriter` over `DescriptorStream`, not `Console.Out`, so `MillerSystem.IsProcessTerminal` cannot tell. The name needs `GetFileInformationByHandleEx`, which belongs in `Snip.StandardStreams`, a shared layer: a question such as "is this writer the process's own output, and is that an MSYS terminal?". The .NET API and the MCP server must stay "never a terminal".

## Acceptance criteria

- [ ] Unit tests pin which pipe names are an MSYS or Cygwin terminal and which are not.
- [ ] The measurement above, repeated in mintty with `MSYS=disable_pcon`, gives mlr's bytes; the result is under Notes.
- [ ] The BL-725 line is gone from `KnownDifferences.txt`.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: fb419388 a2242bb8 807c522e 45a3a303.
