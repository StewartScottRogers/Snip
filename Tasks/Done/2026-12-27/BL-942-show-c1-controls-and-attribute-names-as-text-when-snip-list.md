---
id: BL-942
title: Show C1 controls and attribute names as text when snip list writes to a terminal
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-732]
touches: [Original/Eza/Snip.Eza.Render.UnitLibrary/Names, Original/Eza/Snip.Eza.Render.UnitLibrary/CLAUDE.md, Original/Eza/Snip.Eza.Render.UnitTests/Names, Original/Eza/Snip.Eza.UnitLibrary/EzaConsole.cs, Original/Eza/Snip.Eza.UnitLibrary/EzaHost.cs, Original/Eza/Snip.Eza.UnitLibrary/Settings/EzaSettingsBuilder.cs, Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaListingWriter.cs, Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaReadFailures.cs, Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaFileError.cs, Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaRowDetails.cs, Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaGitCells.cs, Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaGitColumns.cs, Original/Eza/Snip.Eza.UnitLibrary/EzaCommand.cs, Original/Eza/Snip.Eza.UnitTests, Documentation/Product/Upstreams/Eza.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-24
completed: 2026-12-27
---
# BL-942 — Show C1 controls and attribute names as text when snip list writes to a terminal

## Goal

At a terminal, no name that `snip list` prints can send the terminal a command. To a pipe or a file every byte stays eza's.

## Context

Decided in ADR-0415. eza is EUPL-1.2: never read its source; measure the binary. eza 0.23.5 escapes C0 controls and DEL in names and lets the rest through (ADR-0334), and `snip list` does the same. At a terminal:

- C1 controls (U+0080 to U+009F) are escaped as the C0 controls are, `\u{9b}`, painted `cc` and counted in the width: in names, `--absolute` paths, link targets, broken ones too, a FILE's parent and directory headings.
- In an extended attribute's name under `-@` the C0 controls, DEL and C1 controls are escaped in the same way, in the paint of the line (`xa`). Its value already is.
- So is the source of a mount under `-M`.
- Paths on standard error, when standard error itself is a terminal: C0, DEL and C1. First see what `EzaFileError` and `EzaReadFailures` already escape.

Unchanged: the address of `--hyperlink`, which is percent-encoded, and format and bidirectional characters. `NameSettings` can carry the choice to `ControlCharacters`; it comes from `EzaHost.OutputIsTerminal`, never from whether there are colours, so `--color=always` into a pipe keeps eza's bytes.

## Acceptance criteria

- [x] Unit tests pin what is printed for U+0085, U+009B and U+009F in a name, a link target, a parent and a heading, at a terminal, with and without colour, and not at one.
- [x] A unit test pins the width such a name takes in the grid at a terminal.
- [x] Unit tests pin ESC and U+009B in an attribute name and in a mount's source, at a terminal and not at one.
- [x] A unit test pins an error about a path with ESC and U+009B, with standard error a terminal and not one.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.
- [x] The line for this command in `KnownDifferences.txt` that names this task, and the page under `Documentation/Product/Upstreams`, say what now happens.

## Notes

- Widened `touches` (no task in Doing names these): `EzaCommand.cs`, because a usage error quotes arguments, which a glob fills with file names; `EzaGitCells.cs` and `EzaGitColumns.cs`, because a `--git-repos` branch name may hold C1 controls.
- Errors: `EzaFileError` already quotes every control as eza does, on any standard error. `EzaReadFailures` printed paths as they were.
- Measured on eza 0.23.5 (Linux x86_64): a FILE's parent has its C0 controls painted `cc`. `snip list` painted them `lp`; fixed here.
- No ADR: ADR-0415 decides all of it.

## Log

- 2026-12-24: Created.
- 2026-12-27: Backlog -> Doing. Criteria at claim: 366dcf55 75917993 7c5d7046 95d812d6 45a3a303 4ee1942c.
- 2026-12-27: Doing -> Done. At a terminal snip list writes C1 controls, control characters in attribute names and mount sources, branch names and quoted messages as text (ADR-0415).
