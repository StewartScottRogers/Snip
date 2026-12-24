---
id: BL-714
title: Take links with characters outside ASCII out of --ansi text in Snip.Fzf.Filter as fzf does
priority: Normal
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Filter.UnitLibrary/FzfAnsiCodes.cs, Original/Fzf/Snip.Fzf.Filter.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-714 — Take links with characters outside ASCII out of --ansi text in Snip.Fzf.Filter as fzf does

## Goal

The text `snip fuzzy --ansi` matches and prints leaves out an operating system command (`ESC ]`) that holds characters outside ASCII, as fzf 0.76.0 does.

## Context

`FzfAnsiCodes` takes only `[\x20-\x7e]*` between `ESC ] number ;` and BEL or `ESC \`. fzf (`nextAnsiEscapeSequence` in `src/ansi.go`) takes any text whose first character is at or above U+0020, up to the next BEL or ESC, and also ends the exact text `ESC ]8;; ESC` there. Measured: for the line `b ESC ]8;;é BEL c` (without the spaces), `fzf --ansi -f bc` prints `bc`, and `snip fuzzy --ansi -f bc` prints `b8;;é`, the BEL and `c`; `-f ^foo` misses a line that starts with such a link. The interactive list reads the same text as fzf does since BL-440 (`FzfAnsiEscapes` in `Snip.Fzf.Terminal`, which `Snip.Fzf.Filter` references since BL-594), so a match there can also colour the wrong characters.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Filter.UnitTests` give the text the pinned fzf prints for a link with a character outside ASCII, a link with a control character in it, and `ESC ]8;; ESC` at the end of the text.
- [ ] `Measure-CodeQuality.ps1 -Library Snip.Fzf.Filter.UnitLibrary` passes every gate.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: d77673d3 bcf29387.
