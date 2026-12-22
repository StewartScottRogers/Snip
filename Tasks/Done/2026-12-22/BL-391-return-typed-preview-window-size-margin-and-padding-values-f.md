---
id: BL-391
title: Return typed preview window, size, margin and padding values from fzf's interactive option checks
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-389]
touches: [Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfPreviewWindowChecks.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfLayoutChecks.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/Typed/PreviewWindow, Original/Fzf/Snip.Fzf.Options.UnitLibrary/Typed/Sizes, Original/Fzf/Snip.Fzf.Options.UnitTests/Typed/PreviewWindowTypedTests.cs, Original/Fzf/Snip.Fzf.Options.UnitTests/Typed/SizesTypedTests.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfValueChecks.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionTable.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/Typed/Border/FzfBorderStyles.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-391 — Return typed preview window, size, margin and padding values from fzf's interactive option checks

## Goal

`FzfPreviewWindowSpec.From(options)` and `FzfSizes.From(options)` give the finder typed values for `--preview-window`, `--height`, `--min-height`, `--margin`, `--padding`, `--layout`, `--tmux/--popup` built by the same code ADR-0144's checks run.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). `FzfPreviewWindowChecks.cs` translates `parsePreviewWindowImpl` and `FzfLayoutChecks.cs` translates `parseSize`, `parseMargin` and `parseTmuxOptions`; both only validate. Return: the preview window spec (position up/down/left/right with the `next` and responsive alternatives, size with percent or absolute and its sign for `-` offsets, border style, wrap, cycle, follow, hidden, scroll offset expression `+SCROLL[OFFSETS][/DENOM]`, header lines `~N`, `default` reset), merged over every earlier occurrence (BL-389); sizes as fixed-or-percent values with the four margin and padding sides; the layout (default, reverse, reverse-list); the popup options kept as parsed (they are not acted on, ADR-0161). Types go in `Typed/`, one file per type.

## Acceptance criteria

- [x] `Typed/PreviewWindowTypedTests.cs` pins the spec for `right,50%`, `up,3,border-bottom`, `down,~2,+{2}+3/3,wrap,cycle,hidden`, a `default` reset and two merged occurrences.
- [x] `Typed/SizesTypedTests.cs` pins `--height=40%`, `--height=~10`, `--height=-3`, one to four value `--margin` and `--padding` forms, and each `--layout` word.
- [x] No existing Options test changes its expectation.
- [x] `dotnet build Snip.Fzf.Options.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Options.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Options.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Text.RegularExpressions` is not needed; the grammars are the existing checks in this library, which already translate fzf's own parsers. Return typed records from them rather than parse a second time.

- 2026-12-18 (BL-391 run): touches widened, after BL-390 reached Done and with no task in Doing touching them, by `FzfValueChecks.cs` and `FzfOptionTable.cs` (the `--height`, `--min-height` and `--layout` checks now run `FzfLayoutChecks.ParseHeight`/`ParseMinimumHeight`/`ParseLayout`, so the typed values and the checks are one parser; the old `CheckHeight` accepted `--height=150%` and named `~abc` in its error, where fzf 0.76.0 says `height too large (max: 100%)` and `not a valid integer: abc`) and `Typed/Border/FzfBorderStyles.cs` (`FullPresetStyle` made internal so the preview applies `--style full:STYLE` with the same code). BL-390 left the preview's border to this task, so `FzfPreviewWindowSpec.From(options, platformDefault)` folds `--preview-window`, `--preview-border`, `--no-preview-border` and `--style` over `FzfOptions.InteractiveOrder`, taking the platform default as `FzfBorderStyles.From` does. A `default` keyword after `<N(...)` in the same value resets the threshold to 0 but fzf still applies the alternative (its `alternative` variable survives); this is translated as is.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 2ba5b369 6b850f31 35803a1c 53074091.
- 2026-12-18: Delivered. `FzfSizes.From(options)` (Typed/Sizes) gives height (`~`, `-`, percent or lines), min-height, four-sided margin and padding, layout (with `--reverse`/`--no-reverse`) and the popup as parsed, folded over `InteractiveOrder` with every `--no-` form; `FzfPreviewWindowSpec.From(options, platformDefault)` (Typed/PreviewWindow) gives position, size, border, switches, header lines, a typed scroll expression and the `<N(...)` alternative. Both are built by the parsers the checks run (`FzfLayoutChecks`, `FzfPreviewWindowChecks.ApplyPreviewWindow`). Every error text and accepted form pinned was measured on fzf 0.76.0 (Windows, `fzf -f x`). 117 new tests; Options 674 tests green; Measure-CodeQuality 100% line and branch, 0 failing members.
- 2026-12-18: Doing -> Done. FzfSizes.From and FzfPreviewWindowSpec.From return typed height, min-height, margin, padding, layout, popup and preview window values from the same parsers the checks run
