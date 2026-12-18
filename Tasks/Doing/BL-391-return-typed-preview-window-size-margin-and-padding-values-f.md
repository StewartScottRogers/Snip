---
id: BL-391
title: Return typed preview window, size, margin and padding values from fzf's interactive option checks
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-389]
touches: [Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfPreviewWindowChecks.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfLayoutChecks.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/Typed/PreviewWindow, Original/Fzf/Snip.Fzf.Options.UnitLibrary/Typed/Sizes, Original/Fzf/Snip.Fzf.Options.UnitTests/Typed/PreviewWindowTypedTests.cs, Original/Fzf/Snip.Fzf.Options.UnitTests/Typed/SizesTypedTests.cs]
requirement: none
created: 2026-12-18
completed:
---
# BL-391 — Return typed preview window, size, margin and padding values from fzf's interactive option checks

## Goal

`FzfPreviewWindowSpec.From(options)` and `FzfSizes.From(options)` give the finder typed values for `--preview-window`, `--height`, `--min-height`, `--margin`, `--padding`, `--layout`, `--tmux/--popup` built by the same code ADR-0144's checks run.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). `FzfPreviewWindowChecks.cs` translates `parsePreviewWindowImpl` and `FzfLayoutChecks.cs` translates `parseSize`, `parseMargin` and `parseTmuxOptions`; both only validate. Return: the preview window spec (position up/down/left/right with the `next` and responsive alternatives, size with percent or absolute and its sign for `-` offsets, border style, wrap, cycle, follow, hidden, scroll offset expression `+SCROLL[OFFSETS][/DENOM]`, header lines `~N`, `default` reset), merged over every earlier occurrence (BL-389); sizes as fixed-or-percent values with the four margin and padding sides; the layout (default, reverse, reverse-list); the popup options kept as parsed (they are not acted on, ADR-0161). Types go in `Typed/`, one file per type.

## Acceptance criteria

- [ ] `Typed/PreviewWindowTypedTests.cs` pins the spec for `right,50%`, `up,3,border-bottom`, `down,~2,+{2}+3/3,wrap,cycle,hidden`, a `default` reset and two merged occurrences.
- [ ] `Typed/SizesTypedTests.cs` pins `--height=40%`, `--height=~10`, `--height=-3`, one to four value `--margin` and `--padding` forms, and each `--layout` word.
- [ ] No existing Options test changes its expectation.
- [ ] `dotnet build Snip.Fzf.Options.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Options.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Options.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Text.RegularExpressions` is not needed; the grammars are the existing checks in this library, which already translate fzf's own parsers. Return typed records from them rather than parse a second time.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 2ba5b369 6b850f31 35803a1c 53074091.
