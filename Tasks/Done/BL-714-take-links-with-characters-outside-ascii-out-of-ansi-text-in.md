---
id: BL-714
title: Take links with characters outside ASCII out of --ansi text in Snip.Fzf.Filter as fzf does
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfAnsiCodes.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfFilterItem.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Filter.UnitTests, Original/Fzf/Snip.Fzf.Finder.UnitLibrary/Loop/FzfFinderPlaceholderState.cs, Original/Fzf/Snip.Fzf.Finder.UnitTests/Loop/FzfFinderChildStateTests.cs, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/FzfDifferentialTests.cs, Documentation/Product/Upstreams/Fzf.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-714 — Take links with characters outside ASCII out of --ansi text in Snip.Fzf.Filter as fzf does

## Goal

The text `snip fuzzy --ansi` matches and prints leaves out an operating system command (`ESC ]`) that holds characters outside ASCII, as fzf 0.76.0 does.

## Context

`FzfAnsiCodes` takes only `[\x20-\x7e]*` between `ESC ] number ;` and BEL or `ESC \`. fzf (`nextAnsiEscapeSequence` in `src/ansi.go`) takes any text whose first character is at or above U+0020, up to the next BEL or ESC, and also ends the exact text `ESC ]8;; ESC` there. Measured: for the line `b ESC ]8;;é BEL c` (without the spaces), `fzf --ansi -f bc` prints `bc`, and `snip fuzzy --ansi -f bc` prints `b8;;é`, the BEL and `c`; `-f ^foo` misses a line that starts with such a link. The interactive list reads the same text as fzf does since BL-440 (`FzfAnsiEscapes` in `Snip.Fzf.Terminal`, which `Snip.Fzf.Filter` references since BL-594), so a match there can also colour the wrong characters.

## Acceptance criteria

- [x] Tests in `Snip.Fzf.Filter.UnitTests` give the text the pinned fzf prints for a link with a character outside ASCII, a link with a control character in it, and `ESC ]8;; ESC` at the end of the text.
- [x] `Measure-CodeQuality.ps1 -Library Snip.Fzf.Filter.UnitLibrary` passes every gate.

## Notes

- One reader: `Snip.Fzf.Filter` had its own copy of the escape sequence pattern. fzf reads both the text it matches and the text it draws with `nextAnsiEscapeSequence`, so the filter and the finder's placeholders now use `FzfAnsiEscapes` and the copy is gone, as ADR-0336 decided for colours. No new ADR.
- `touches` widened: `FzfFilterItem.cs` and `FzfFinderPlaceholderState.cs` called the copy (a `{}` in a command showed the link's text too), their tests, `FzfDifferentialTests.cs`, and the documents that describe the gap. No other task in Doing named them.
- The copy also differed from fzf in `ESC \` with parameters (`ESC \5m`), an ESC before or a backspace after a character past U+FFFF (half of it stayed), and `ESC ]0; BEL`, of which fzf takes out only `ESC ]`.
- Compared in bulk with the pinned fzf: 3,000 to 4,000 random lines a run, 20 option sets, with and without `--read0`. What is left is not in the reader: accented letters (BL-894, with or without `--ansi`), a link left open before a field that starts with `\` (BL-896), and bytes that are not UTF-8 (BL-465).
- Time: lines of 2 to 7 MB made only of `ESC ]`, `ESC [`, `ESC ]8;;`, an endless link, digits or parameters take time in proportion to their length.
- What fzf leaves for the terminal, and snip with it, is listed in BL-895.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: d77673d3 bcf29387.
- 2026-12-24: Doing -> Done. snip fuzzy --ansi takes links and other operating system commands with characters outside ASCII out as fzf does, through the one escape reader the list and preview use.
