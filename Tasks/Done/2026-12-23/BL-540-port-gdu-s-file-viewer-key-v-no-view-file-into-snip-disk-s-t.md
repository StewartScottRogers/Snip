---
id: BL-540
title: Port gdu's file viewer key (v, --no-view-file) into snip disk's terminal UI
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-534]
touches: [Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/Viewing, Original/Gdu/Snip.Gdu.Tui.UnitTests/Actions/Viewing, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Actions/KeyActionCatalogue.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Screen/StyledText.cs, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/Snip.Gdu.Tui.UnitLibrary.csproj, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/TuiSession.cs, Original/Gdu/Snip.Gdu.Tui.UnitTests/TuiSessionTests.cs, Documentation/Product/Upstreams/Gdu.md]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-540 — Port gdu's file viewer key (v, --no-view-file) into snip disk's terminal UI

## Goal

v shows the selected file's content in a scrolling page as gdu 6.0.0 does, compressed files included, and --no-view-file turns it off.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. Read the file as it is scrolled, never whole; its bytes must not reach the terminal as escape sequences.

## Acceptance criteria

- [x] Tests pin the page, scrolling, leaving it, a file that cannot be read, a gzip file, and a file holding escape sequences.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- 2026-12-23: `touches` widened, no Doing task named these files: `Screen/StyledText.cs` tells the columns of a character to the wrapping, the
  project file references `Snip.Decompression`, an error takes the place of the one before it in `TuiSession.cs` as in gdu, and the project's CLAUDE.md, `Gdu.md` and ADR-0313 describe the viewer.
- 2026-12-23: Compared with the pinned gdu 6.0.0 in a pseudo-terminal, screen by screen. Windows, 80 columns by 20 rows: 33 files and key
  sequences (long, empty, tabs, wrapping, escape sequences and invalid UTF-8, whole and damaged gzip, bzip2 and xz), a denied, a
  locked and a deleted file, a junction, `--no-view-file` and an export whose files are not there or whose root holds a NUL. Linux, 100 by 20: a file,
  a pipe, a socket, a device, links to each and to nothing, a loop, a denied file and a name that is not UTF-8. The differences left are ADR-0313's,
  where a dialog breaks a long path (BL-780), how a row with emoji is drawn, and disk usage on a compressed volume (BL-779). Not compared: macOS.
- 2026-12-23: Memory, measured with a debug build: 69 MB at most for a gzip file of 4 GiB of text after 400 presses of G, and 148 MB for one line of
  200 MiB read to its end. q while 800 more presses of G were waiting left the first at once.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: e2978968 96de3cbe.
- 2026-12-23: Doing -> Done. v views the selected file as gdu 6.0.0 does; build, fast tests and every quality gate pass.
