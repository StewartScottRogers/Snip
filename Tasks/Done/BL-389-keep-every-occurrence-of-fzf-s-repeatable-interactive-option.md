---
id: BL-389
title: Keep every occurrence of fzf's repeatable interactive options in FzfOptions
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptions.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionSetters.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfOptionTable.cs, Original/Fzf/Snip.Fzf.Options.UnitTests/FzfRepeatedOptionTests.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-389 — Keep every occurrence of fzf's repeatable interactive options in FzfOptions

## Goal

`FzfOptions` keeps every occurrence, in order, of the interactive options fzf accumulates, so the finder's parts can rebuild fzf's final state; today `InteractiveSettings` keeps only the last value.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf 0.76.0 applies some options cumulatively: repeated `--bind` adds bindings (a later one for the same key wins), repeated `--color` merges colour settings, `--preview-window` merges onto the previous value, `--expect` accumulates keys, `--walker-skip` and `--walker-root` replace or extend. Find each one in fzf's `src/options.go` at v0.76.0 (MIT, translation allowed, ADR-0003) and confirm with the pinned binary where the source is unclear. `FzfOptions.InteractiveSettings` (`ImmutableDictionary<string, string?>`) stores the last value only; `FzfOptionSetters.cs` and `FzfOptionTable.cs` fill it.

Add `FzfOptions.InteractiveOccurrences` (an immutable dictionary of option name to the ordered list of values given, `FZF_DEFAULT_OPTS` first, then the command line) for exactly the options that accumulate; keep `InteractiveSettings` unchanged for the rest. Record in the XML documentation which options are in it and why.

## Acceptance criteria

- [x] `Snip.Fzf.Options.UnitTests/FzfRepeatedOptionTests.cs` pins, for `--bind`, `--color`, `--preview-window`, `--expect` and `--walker-skip`, that two occurrences are both kept in order, and that a value from `FZF_DEFAULT_OPTS` precedes one from the command line.
- [x] `FzfOptions.Default.InteractiveOccurrences` is empty and no existing Options or Filter test changes.
- [x] `dotnet build Snip.Fzf.Options.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Options.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Options.UnitLibrary` passes every gate.

## Notes

BCL survey: nothing new beyond `System.Collections.Immutable` (already used) and `System.Collections.Generic`; fzf's option bookkeeping is the upstream's own behaviour, hand-built.

- 2026-12-18 (BL-389 run): fzf 0.76.0 `src/options.go` read (MIT, recorded in Fzf.md): `--bind` (parseKeymap into the keymap), `--color` (parseTheme onto the theme; no value resets to EmptyTheme), `--preview-window` (parsePreviewWindow onto the layout) and `--expect` (maps.Copy; `--no-expect` clears) combine; `--walker-skip` and `--walker-root` replace. Kept: bind, color, preview-window, expect, walker-skip (the last because the criterion names it; documented as replacing). `--no-expect` empties the expect list; `--color` without a value is a null entry. Typed `Expect` now accumulates too, as fzf does.
- Measured with the pinned fzf.exe 0.76.0: `--bind "start:print(a)" --bind "load:print(b)+accept"` prints a, b, one; `--bind "load:print(a)+accept" --bind "load:print(b)+accept"` prints b, one; the same with the first in FZF_DEFAULT_OPTS prints b, one; `--preview-window=hidden --preview-window=up` never runs the preview, `... up,default` does. `--color` layering is not observable without a screen and the walker needs a terminal on standard input; both taken from the source.
- For BL-390: `--no-color`, `+2`/`--no-256`, `--style`, `--preview-border`/`--no-preview-border` and `--toggle-sort` also change the theme, preview window or keymap in fzf; they stay in InteractiveSettings, so their order relative to the occurrences here is not kept.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: eca9e411 f3bc02dc 53074091.
- 2026-12-18: Doing -> Done. FzfOptions.InteractiveOccurrences keeps every --bind, --color, --preview-window, --expect and --walker-skip value in order, FZF_DEFAULT_OPTS first
