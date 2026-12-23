---
id: BL-533
title: Compare snip disk's terminal UI with the pinned gdu in a pseudo-terminal
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Conformance/Gdu, Conformance/Harness, Conformance/Fzf, Snip.slnx, Original/Fzf/Snip.Fzf.Terminal.UnitLibrary/Screen, Original/Fzf/Snip.Fzf.Terminal.UnitTests/Screen, Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md, Documentation/Product/Upstreams/Fzf.md, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-22
completed:
---
# BL-533 — Compare snip disk's terminal UI with the pinned gdu in a pseudo-terminal

## Goal

An Integration test sends the same keys to snip disk and the pinned gdu in a pseudo-terminal and compares the screens.

## Context

Follows BL-276 (ADR-0196; Original/Gdu/Snip.Gdu.Tui.UnitLibrary/CLAUDE.md says how to add a key). gdu's internal/tui at v6.0.0 may be read (MIT); the pinned gdu 6.0.0 decides: measure it in a pseudo-terminal before pinning a text. BL-276 compared them by hand on Windows (list, open and leave, every toggle and sort, narrow, no colours, several roots, help, -C --si -M, -f, a file root, a missing root). ConPTY gives blank cells an arbitrary foreground: compare the text of every cell and the background, and the foreground only where there is text. gdu asks before quitting once a scan took 3 seconds, which a loaded machine reaches.

## Acceptance criteria

- [ ] An Integration test runs those cases on Windows, ends Inconclusive without the pinned gdu, and names each known difference (ADR-0196).
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for the libraries changed.

## Notes

- Decided in ADR-0310. The fzf tests' pseudo-terminal moved to `Snip.Conformance.PseudoTerminal.IntegrationTests`, where `ConPtySession` is
  its Windows half; `GduScreens` runs gdu and snip side by side and compares after every key.
- `touches` widened: the fzf tests name the moved driver, `AnsiScreen` needed `ESC[nX`, which ConPTY writes, and the documents say where it all is.
- Found: a path too long for the terminal is cut off elsewhere than gdu cuts it, in the listing's path line too (added to BL-574).

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 7aef14b9 96de3cbe.
