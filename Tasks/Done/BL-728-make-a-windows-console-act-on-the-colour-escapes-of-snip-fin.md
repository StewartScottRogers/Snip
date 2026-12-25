---
id: BL-728
title: Make a Windows console act on the colour escapes of snip find, search, list, view, json and data
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-308]
touches: [Hosts/Snip/Snip.Console, Hosts/Snip/Snip.Console.UnitTests, Shared/StandardStreams, Shared/TerminalDevices/Snip.TerminalDevices.UnitLibrary, Original/Gdu/Snip.Gdu.UnitLibrary, Original/Gdu/Snip.Gdu.UnitTests, Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests, CommandLine/Composition/Snip.Composition.UnitTests/ConsoleModeTests.cs, Hosts/Api/Snip.Api.UnitTests/SnipClientConsoleModeTests.cs, Hosts/Mcp/Snip.Mcp.UnitTests/SnipMcpHostConsoleModeTests.cs, Conformance/Harness/Snip.Conformance.IntegrationTests/WindowsConsoleColourTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-23
completed: 2026-12-25
---
# BL-728 — Make a Windows console act on the colour escapes of snip find, search, list, view, json and data

## Goal

In a Windows console window that starts without virtual terminal processing, every `snip` command that writes colour escapes shows colours, not the escapes' text.

## Context

Found by BL-308 (ADR-0294). A console window (`conhost`) on Windows starts with output mode 3: escapes are shown as text. Windows Terminal's pseudo-console starts with mode 7. `snip disk` turns the mode on itself (`WindowsConsoleEscapes` in `Snip.Gdu`), and `Shared/TerminalDevices` does for full-screen programs. A search of the code found no other place that does, so the other commands' colours are probably shown as `←[31m` there; this was not measured. Measure each command and its pinned upstream in such a window first, then prefer one place all ports use over one copy a port.

## Acceptance criteria

- [x] The task's Notes record, for each command that colours its output, what it and its upstream show in a console window that starts with mode 3.
- [x] Each command found to show escapes as text shows colours there, and the call that turns the mode on exists once in the code.
- [x] Redirected output is unchanged: the fast tests and the differential tests are green.

## Notes

- `touches` widened: the gdu and bat ports held a copy each of the call, `Shared/TerminalDevices` a third import, and the rest are
  tests and documents. No other task in Doing named these files.
- Measured on 2026-12-25 in a console without a window, its output mode set to 3 before each run, reading its screen and mode
  afterwards. "Text" is `←[31m` on the screen. "Left" is the mode after the run.

  | Command | snip before | snip now | Upstream |
  |---|---|---|---|
  | `find` | text, left 3 | colours, left 7 | fd: colours, left 7, also with `NO_COLOR`, `--color never` and output in a file |
  | `search` | text, left 3 | colours, left 7 | rg: colours, left 7, also without colour; 3 with output in a file |
  | `list` | text, left 3 | colours, left 7 | eza: colours, left 7, also with output in a file; 3 with `NO_COLOR` or `--color never` |
  | `view` | colours, left 7 | the same | bat: colours, left 7, whatever the options and redirections |
  | `json -C` | text, left 3 | colours, left 7 | jq: colours, left 7, also with `-M`; 3 with output in a file |
  | `data` | text, left 3 | colours, left 7 | mlr: colours, left 7, also with `-M`; 3 with output in a file |
  | `disk` | colours, left 7 | the same | gdu: colours, left 7, also with `NO_COLOR` and `-c` |

  No upstream sets the mode back at its end, after an error or on Ctrl+C, and snip does not either. `snip csv`, `snip duplicates` and
  `snip fuzzy` outside its finder write no colours and leave the mode alone, as fzf does; duff and csvkit have no Windows release.
- With `NO_COLOR`, `--color never`, `-M` or a pipe, snip makes no call and leaves mode 3 (ADR-0450).
- Differential tests against the pinned upstreams: green for rg, eza, bat, jq and fzf. Five cases
  failed under full load, all timeouts or fd's own order when slow (two gdu, one fd, two mlr), and passed when run alone.
- `snip json` colours only with `-C`, also at a terminal: that is a line in `KnownDifferences.txt`.

## Log

- 2026-12-23: Created.
- 2026-12-25: Backlog -> Doing. Criteria at claim: 1d46031c ca4875af dd735875.
- 2026-12-25: Doing -> Done. The snip executable turns escapes on at the first one it writes to a Windows console
