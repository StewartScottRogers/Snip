---
id: BL-795
title: Paint the escapes in a FILE's parent in snip list as eza does
priority: Low
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Eza/Snip.Eza.UnitLibrary/Listing/EzaListingWriter.cs, Original/Eza/Snip.Eza.Render.UnitLibrary/Names, Original/Eza/Snip.Eza.Render.UnitTests/Names, Original/Eza/Snip.Eza.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-795 — Paint the escapes in a FILE's parent in snip list as eza does

## Goal

`snip list --color=always dir/file` paints the escape of a control character in the FILE's parent `cc`, as eza 0.23.5 does.

## Context

Found in BL-591 on Linux (ADR-0334). For the FILE `d<ESC>x/f` eza prints `ESC[36mdESC[31m\u{1b}ESC[36mx/ESC[0mf`; snip prints
`ESC[36md\u{1b}x/ESC[0mf`: escaped, but the escape is painted `lp`. `EzaListingWriter.QuotedParent` passes the parent through
`NameQuoting.Apply`, which returns text already escaped, so `NameCell` cannot tell an escape from the same text in a name. Hand
`EntryName.Parent` over quoted but not escaped, and split it with `ControlCharacters.Spans` in `NameCell`. The text must never reach
the terminal unescaped. eza is EUPL-1.2: measure the binary, never read its source.

## Acceptance criteria

- [ ] Unit tests pin the painted parent, with a control character, quoted and not, to eza's measured bytes, and a plain one stays escaped.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 on every changed library passes every gate.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
