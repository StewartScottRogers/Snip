---
id: BL-451
title: Read a glob's ** before a backslash as ripgrep and fd do on Windows in Snip.Globset
priority: Low
assignee: Claude
pipeline: direct
depends-on: [BL-035]
touches: [Shared/Globset/Snip.Globset.UnitLibrary/GlobCompiler.cs, Shared/Globset/Snip.Globset.UnitLibrary/GlobOptions.cs, Shared/Globset/Snip.Globset.UnitLibrary/GitignoreGlob.cs, Shared/Globset/Snip.Globset.UnitTests]
requirement: none
created: 2026-12-21
completed:
---
# BL-451 — Read a glob's ** before a backslash as ripgrep and fd do on Windows in Snip.Globset

## Goal

On Windows, `**\` in a glob means what `**/` means, as in ripgrep 16.0.0 and fd 10.5.2, wherever a port asks for it.

## Context

ADR-0009. Found by BL-036's random trees. With `**\` as the only line of a `.ignore` file, both pinned binaries for
Windows ignore every entry and report no error; `Snip.Globset` answers `DanglingEscape`. Upstream takes any separator
of the platform after `**`, and on Windows a backslash is one. The rest of the glob still reads `\` as an escape.
Snip.Globset reads no ambient state, so the platform has to be an option the caller sets. Start in `GlobCompiler`.
Snip.Ignore and the ports then have to pass the option: file that as its own task.

## Acceptance criteria

- [ ] `**\`, `/**\`, `a/**\b` and `**\*.txt` were measured on ripgrep 16.0.0 on Windows and on Linux, with the results under Notes.
- [ ] An additive option of `GlobOptions`, off by default, gives the Windows results, in unit tests; without it the Linux results hold.
- [ ] Measure-CodeQuality.ps1 passes for Snip.Globset.UnitLibrary.

## Notes

## Log

- 2026-12-21: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work the deferred tasks, best first
- 2026-12-27: Backlog -> Doing. Criteria at claim: 8c82223c 5c874ee3 c83c5726.
