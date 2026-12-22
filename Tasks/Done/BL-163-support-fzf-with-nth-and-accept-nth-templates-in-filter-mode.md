---
id: BL-163
title: Support fzf --with-nth and --accept-nth templates in filter mode
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-079]
touches: [Original/Fzf/Snip.Fzf.Filter.UnitLibrary, Original/Fzf/Snip.Fzf.Filter.UnitTests, Original/Fzf/Snip.Fzf.UnitLibrary/FzfFilterMode.cs, Original/Fzf/Snip.Fzf.UnitTests/FzfFilterModeTests.cs, Original/Fzf/Snip.Fzf.UnitTests/FzfCommandTests.cs, Original/Fzf/Snip.Fzf.UnitLibrary/FzfAiHelp.cs, Original/Fzf/Snip.Fzf.Session.UnitLibrary/Items/FzfSessionItem.cs, Original/Fzf/Snip.Fzf.Session.UnitTests/Items/FzfSessionItemTests.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/FzfDifferentialTests.cs, Documentation/Planning/Decisions/ADR-0049-fzf-filter-ranks-by-the-backtraced-match-and-reads-whole-input.md, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Finder.UnitTests/Output/FzfSelectionWriterTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-21
---
# BL-163 — Support fzf --with-nth and --accept-nth templates in filter mode

## Goal

snip fuzzy -f main --accept-nth={1}x -d / prints `Main.gox` and `srcx` as fzf 0.76.0 does, instead of reporting not yet ported.

## Context

BL-079 maps --with-nth/--accept-nth only as field ranges; a template expression (FzfFieldSelection.Ranges null) answers through NotYetPorted (FzfFilterMode.Handles). Measured: `fzf -f main --accept-nth={1}x -d /` prints `Main.gox`, `srcx`; `--with-nth={1}x -d /` prints `Main.go`. FzfFilterSettings carries ranges only: add the template and apply it in FzfFilterItem.

## Acceptance criteria

- [x] Templates in --with-nth and --accept-nth give fzf's measured output, covered by Snip.Fzf.Filter.UnitTests and FzfCommandTests.
- [x] FzfFilterMode.Handles no longer refuses templates.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Fzf.Filter.UnitLibrary,Snip.Fzf.UnitLibrary passes every gate.

## Notes

- Widened `touches`: `FzfSessionItem` tested only `WithNth.Count`, so the finder would have ignored a template; the
  others are the help, ADR and differential test that named templates as missing. No task in Doing touched them.
- `FzfFieldTemplate` (Snip.Fzf.Filter) is fzf's `nthTransformer`; `FzfFilterItem.Create` is the one place that applies it.
- **For the finder:** BL-378 landed first and moved the options mapping to `FzfFilterSettings.From`, which now sets
  `WithNthTemplate` and `AcceptNthTemplate` too. The finder already builds its items from it (`FzfItemStore`) and writes
  `FilterItem.Printed` (`FzfSelectionWriter`), so it matches on and prints templates with no change of its own; a test in
  `FzfSelectionWriterTests` pins it. Its `change-with-nth` action is separate work.
- `FzfFilterItem.Index` in filter mode now counts every record read, not only the candidates: fzf's `{n}` counts header
  lines and what `--tail` drops (`--header-lines=1 --accept-nth={n}` starts at 1).
- Measured on fzf 0.76.0: each placeholder loses its own last delimiter, then --accept-nth strips one more from the whole;
  `{q}`, `{}`, `{+1}`, `{ 1}` and backslashes are plain text; `{0}`, `{,}` and `{-3..1}` stand for nothing.
- Differences left, filed: BL-455 (option values fzf accepts or refuses otherwise, so a template of only `{0}` or `{,}`
  still ends in an error) and BL-456 (candidates that are not valid UTF-8).

## Log

- 2026-12-17: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: 82bd3019 9bcb8ec5 b77809fe.
- 2026-12-21: Doing -> Done. snip fuzzy -f and the finder's items fill --with-nth and --accept-nth templates as fzf 0.76.0 does
