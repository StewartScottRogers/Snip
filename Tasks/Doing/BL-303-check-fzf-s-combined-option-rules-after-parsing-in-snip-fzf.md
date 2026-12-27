---
id: BL-303
title: Check fzf's combined option rules after parsing in Snip.Fzf.Options
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-099]
touches: [Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfSignChecks.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionTable.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfArgumentReader.cs, Original/Fzf/Snip.Fzf.Options.UnitTests]
requirement: none
created: 2026-12-18
completed:
---
# BL-303 — Check fzf's combined option rules after parsing in Snip.Fzf.Options

## Goal

Snip.Fzf.Options makes fzf 0.76.0's checks that combine several options once every option is read (its `validateOptions`), with fzf's exact messages and exit code 2.

## Context

BL-099 (ADR-0144) translated the per-option grammars and, after parsing, the pointer, marker and gutter widths (`FzfSignChecks`). Still missing from fzf's `src/options.go` at v0.76.0 (MIT): `validateSpinner` (`invalid spinner character: "…"`), `--scrollbar` (`--scrollbar should be given one or two characters`, `scrollbar display width should be 1`, reset by `--no-scrollbar`, `--style` presets and `--scrollbar` without a value), adaptive height with a top or bottom percent margin or padding, an `nth` colour (`only ANSI attributes are allowed for 'nth' (regular, bold, underline, reverse, dim, italic, strikethrough)`), `inline` borders outside the header and footer (`inline border is only supported for --header-border, --header-lines-border, and --footer-border`, including through `--style=full:inline`), and `--header-border=inline requires --header-lines-border to be inline or unset`. Also `--walker-root=DIR` followed by more directories: fzf's `nextDirs` takes them after the attached value. Measure every message on the pinned binary first (`Get-UpstreamBinaries.ps1`).

## Acceptance criteria

- [ ] Each message listed under Context is pinned by a unit test in Snip.Fzf.Options.UnitTests, measured on the pinned fzf, with a valid combination of each accepted.
- [ ] `--walker-root=DIR DIR2` keeps both directories when DIR2 exists, as fzf does.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Fzf.Options.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work more deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 0c01f7f2 ff6fca4b 0908397c.
