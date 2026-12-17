---
id: BL-091
title: Port eza's command line into a new Snip.Eza.Options library
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Eza/Snip.Eza.Options.UnitLibrary, Original/Eza/Snip.Eza.Options.UnitTests, Snip.slnx]
requirement: none
created: 2026-12-17
completed:
---
# BL-091 — Port eza's command line into a new Snip.Eza.Options library

## Goal

Snip.Eza.Options parses every option eza 0.23.5 takes into one options record and rejects bad command lines with eza's own messages and exit codes.

## Context

eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation (eza --help, man/eza.1.md, man/eza_colors.5.md). The binary decides the right answer (ADR-0002); measure before pinning output. BCL only. Eza.md holds the option, exit code and environment variable inventory. Create the project with the new-project skill (Original/Eza/Snip.Eza.Options.UnitLibrary and its .UnitTests, one line each in Snip.slnx). eza's parser is clap: optional-value options (-F, --absolute, --color, --icons, --hyperlink) take the next argument as their value; options override right to left unless EZA_STRICT is set. SnipInvocation has no environment seam: take environment lookups as an injected function inside this library, never a change to Snip.Command.Abstractions.

## Acceptance criteria

- [ ] Every option in Eza.md's options table (short, long, = and separate values, bundled short flags such as -1aa) parses into a public options record, with -a counted.
- [ ] Unknown options, invalid values (--sort, --color, --time, --time-style, --absolute, -F), non-numeric -L/-w and a missing value produce eza 0.23.5's standard error text byte for byte, measured from the binary, and exit 2.
- [ ] EZA_STRICT (and EXA_STRICT) conflicts exit 3 with eza's measured message; COLUMNS, NO_COLOR, EZA_COLORS/LS_COLORS, EZA_ICONS_AUTO, EZA_ICON_SPACING, EZA_GRID_ROWS, EZA_STDIN_SEPARATOR, EZA_MIN_LUMINANCE and EZA_OVERRIDE_GIT are read through the injected lookup, EXA_ fallbacks included.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Options.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 7c1180bc 49fc4dba e5fdce0a e2685d6e.
