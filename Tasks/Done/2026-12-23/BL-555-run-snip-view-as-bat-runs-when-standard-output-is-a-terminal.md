---
id: BL-555
title: Run snip view as bat runs when standard output is a terminal: automatic paging, colour and decorations
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-293]
touches: [Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests, Original/Bat/Snip.Bat.Decorations.UnitLibrary/Style, Original/Bat/Snip.Bat.Decorations.UnitTests/Style, Conformance/Bat, Documentation/Product/Upstreams/Bat.md, Documentation/Planning/Decisions/ADR-0319-snip-view-pages-colours-and-decorates-by-itself-at-a-terminal.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-555 — Run snip view as bat runs when standard output is a terminal: automatic paging, colour and decorations

## Goal

snip view writing to a terminal pages (less -R -F -K), colours and decorates as bat 0.27.0 does there with no option given.

## Context

snip view behaves as bat with standard output not a terminal wherever it writes (ADR-0044, ADR-0134), so at a terminal --paging=auto starts no pager and nothing is coloured or decorated. The rules are in App::config, App::style_components and is_interactive_output (src/bin/bat/app.rs, MIT): paging, colour (unless NO_COLOR), decorations, wrapping, the terminal's width and loop_through all depend on it. BatPaging.ForInputs, BatSettings and IPagerProcesses.IsTerminal (ADR-0198) are where to start.

## Acceptance criteria

- [x] With a fake terminal, unit tests pin the paging mode, colour, style components and wrapping bat 0.27.0 chooses for a file, for standard input, with -pp and with NO_COLOR.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.UnitLibrary passes every gate.

## Notes

- `touches` widened to the Style folders of Snip.Bat.Decorations, which decide the default components and the width without a console,
  to Conformance/Bat for the pseudo-terminal test, and to Bat.md and ADR-0319. No other task in Doing names them.
- ADR-0319 holds the decisions and what still differs from bat at a terminal.
- A name with control characters was printed as it was in the header and in errors, piped too. bat makes them visible; so does snip view now.
- Compared with bat 0.27.0: 56 cases in BatTerminalDifferentialTests, all the same, on Linux only. Another 144 were compared by hand in a Linux
  pseudo-terminal: 133 the same, the others in the help and error texts (BL-775), the config file (BL-772), and the theme and syntaxes Snip leaves out.
  About ten were looked at in a Windows pseudo-console, without less and once with it: same text and colours but for BL-774. macOS was not tried.
- On Windows one first run of a just built snip gave nothing for 40 seconds on a busy computer and was ended; 28 more runs were normal.
- Follow-ups: BL-772 (`-n` from the config file, piped), BL-773 (standard input line by line), BL-774 (`?` on a Windows console),
  BL-775 (coloured command line errors, help at the terminal's width). BL-554 (builtin pager) shows more now: `BAT_PAGER=builtin` ends with exit 2.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 35abcab8 e2545c4f.
- 2026-12-23: Doing -> Done. snip view pages, colours and decorates at a terminal as bat 0.27.0 does (ADR-0319)
