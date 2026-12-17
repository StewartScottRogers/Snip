# ADR-0043: The bat port starts with output not to a terminal, and takes bat's bundled syntaxes and themes one licence at a time

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-024)

## Context

bat 0.27.0 is dual-licensed MIT or Apache-2.0, so its own Rust source may be read and translated
(ADR-0003). But most of what bat prints in colour comes from data, not bat's code: 94 Git
submodules under `assets/syntaxes` and `assets/themes` (Sublime Text syntax definitions and
TextMate themes), each by a third party under its own licence, compiled into `syntaxes.bin` and
`themes.bin`. bat is also an interactive program: with a terminal it pages through `less`, sets
the terminal title and asks the terminal for its background colour to pick a theme.

## Decision

1. **Scope.** The first port covers bat with standard output not a terminal, as scripts and the
   differential tests run it: plain output, and decorations and colour when `--decorations=always`,
   `--color=always` or `-f` ask for them. Paging through a pager, `--set-terminal-title` and
   terminal colour-scheme detection (`--theme=auto` asking the terminal) are later tasks, filed by
   the wiring task; until then Snip behaves as bat does with no terminal.
2. **Assets, one licence at a time.** A syntax definition or theme is read or bundled only after
   its own licence (from its submodule at the commit v0.27.0 pins) is recorded, one row each, in
   `Documentation/Product/Upstreams/Bat.md`. Assets under a licence that allows redistribution
   with attribution are embedded as resources in `Snip.Bat.Syntax` or `Snip.Bat.Themes`, and
   their notices go into Snip's acknowledgements text, which `snip view --acknowledgements`
   prints as bat's does. An asset whose licence does not allow that is left out and listed in
   `KnownDifferences.txt`.
3. **Engines by hand.** The Sublime syntax engine (syntect's job in bat) is built in
   `Snip.Bat.Syntax` on `System.Text.RegularExpressions`, the TextMate theme reader in
   `Snip.Bat.Themes` on the BCL's XML reader. No package.

## Consequences

- The plain, numbered and decorated paths can be ported and tested before any asset is imported.
- Every imported asset costs one licence row; the import task for syntaxes and the one for themes
  each carry that inventory.
- Where Oniguruma regular expressions in a syntax definition differ from .NET's, the Syntax part
  translates them; a pattern it cannot translate is a known difference, recorded one line each.
