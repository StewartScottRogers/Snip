---
id: BL-042
title: Port fd's coloured output (--color, LS_COLORS) into Snip.Fd.Output
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-008]
touches: [Original/Fd/Snip.Fd.Output.UnitLibrary/FdColour*.cs, Original/Fd/Snip.Fd.Output.UnitTests/FdColour*.cs, Original/Fd/Snip.Fd.Output.UnitLibrary/FdResultFormatter.cs, Original/Fd/Snip.Fd.Output.UnitTests/FdResultFormatterTests.cs]
requirement: none
created: 2026-12-16
completed: 2026-12-16
---
# BL-042 — Port fd's coloured output (--color, LS_COLORS) into Snip.Fd.Output

## Goal

With `--color always` (and `auto` on a terminal), Snip.Fd.Output prints each result coloured byte for byte as fd 10.5.2 does, from `LS_COLORS` or fd's default colours.

## Context

BL-008 ported the uncoloured output (`FdResultFormatter`, ADR-0017) and left colour out: fd colours the parent directory and the file name separately and the trailing separator after a directory. Measure the pinned fd 10.5.2 (`--color always`, with and without `LS_COLORS`, with `-0`, `--path-separator` and `--format`) before pinning any byte. Put the `LS_COLORS` parser in its own `FdColour*.cs` files.

## Acceptance criteria

- [x] `FdResultFormatter` with colour on prints the ANSI bytes fd 10.5.2 printed for a file, a directory and an executable, with the default colours and with a given `LS_COLORS`, pinned in named unit tests.
- [x] Measure-CodeQuality.ps1 passes for Snip.Fd.Output.UnitLibrary.

## Notes

- Measured fd 10.5.2 on Windows (--color always, LS_COLORS unset, empty and given, -0, --path-separator, --format, -a); rules and decisions in ADR-0020. fd's default table copied byte for byte from the release binary into FdColourDefaults.cs (matches FdColour*.cs in touches).
- Executables cannot be measured on Windows: ex wins over a suffix as in GNU ls, built-in ex=01;32 (dircolors default); recorded in ADR-0020.
- The formatter takes the table as an optional constructor argument and isExecutable as an optional parameter, so FdOutputSettings.cs (outside touches) is unchanged.
- Filed BL-045 (depends on BL-010) to pass --color and LS_COLORS from snip find to the formatter: no command uses Snip.Fd.Output yet.
- Snip.Fd.Output.UnitTests: 122 passed; Measure-CodeQuality: 100% line, 100% branch, worst CRAP 10. Full build clean, fast tests green (23 projects).

## Log

- 2026-12-16: Created.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 471ea838 2b037461.
- 2026-12-16: Doing -> Done. FdResultFormatter paints results byte for byte as fd 10.5.2 with LS_COLORS or fd's own table
