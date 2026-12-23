# ADR-0190 — snip view colours through a line of segments and leaves unlicensed syntaxes plain

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-292)
- Changed in part by ADR-0314

## Context

ADR-0134 left colour out of `snip view`. bat 0.27.0's `InteractivePrinter::print_line` (src/printer.rs, MIT) mixes
highlighting, `-H`'s background, escape sequences and wrapping in one method. BL-293 to BL-298 change parts of the same
code. Snip bundles 172 of bat's 188 listed syntaxes (ADR-0044), and .NET's regular expressions lack some of Oniguruma's.

## Decision

- **A line is a list of segments.** `StyledLine` holds text with the function that paints it; a segment without one is
  a raw escape sequence. `StylePrinter` and `LineWrapper` measure and wrap the text and paint each piece they write, so
  coloured and uncoloured output share one path. `LinePreparation`, `LineHighlighter` and `LinePainter` are the steps
  before it, each in its own file.
- **A reference to a syntax Snip does not bundle marks nothing.** bat's builtin rules for F#, INI and SSH Config
  map to no syntax, and an embedded or included syntax that is absent is an empty context. The text prints in the plain
  text colour; the file never fails with an error bat does not give.
- **Patterns are translated further.** Nested classes and `&&` are merged or become alternatives and lookaheads,
  characters past U+FFFF in a class become surrogate pairs, and the JavaScript syntax's recursive parentheses become a
  .NET balancing group. A pattern .NET still cannot compile never matches (10 of 9,708, in Regular Expressions
  (Elixir), PowerShell and Salt State) instead of ending the run.
- **`gutterSettings` counts.** As in syntect, a theme's `gutterSettings` foreground colours the grid and numbers when
  the global settings name no `gutterForeground`.
- **`--help` in colour is always 24-bit**, and `--color=always` colours it where `-f` does not, both as measured.

## Consequences

Over the 252 files of bat's own `tests/syntax-tests/source` with `-f --style=plain --theme=Dracula`, 224 print bat's
bytes, and 20,963 of 22,239 lines match. The rest are unlicensed syntaxes and parser or pattern differences
(BL-529). Escapes in the content are passed through, and the active attributes are written again before each text (BL-296).
Highlighting loads and links every bundled syntax, which costs a coloured run its start-up time.
