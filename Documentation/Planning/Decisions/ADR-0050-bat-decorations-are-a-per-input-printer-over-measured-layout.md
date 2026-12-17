# ADR-0050: bat's decorations are a per-input printer over measured layout

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-116)

## Context

`Snip.Bat.Decorations` must draw bat 0.27.0's `--style` components (header, grid, rule, numbers,
snip), `-n`, `-b`, `--wrap`, `-S` and `--terminal-width` byte for byte, without colour. Tabs,
binary detection and line ranges belong to other parts (BL-115, BL-114), Git change markers to
BL-117, and the command line to BL-113. bat itself builds one printer per input and lays its
panel out once per input.

## Decision

- `StylePrinter` serves one input, as bat's printer does: `WriteHeader`, `WriteLine`, `WriteSnip`,
  `WriteFooter`. It takes lines with tabs already expanded (BL-115), because bat expands tabs from
  the start of the line, so expanding first and wrapping after gives the same bytes.
- The `changes` column is an `ILineChangeMarkers` slot: with no markers the column is left out,
  which is what bat 0.27.0 printed for a file outside Git (measured). BL-117 implements it.
- Layout follows the measured binary, including what reading bat's source alone would miss:
  `--wrap=word` exists in 0.27.0 and drops the whitespace at a break; header lines break by
  character count at the panel's width; an empty input without a header gets no rule either;
  a number wider than four digits widens only its own line's panel; the binary warning goes to
  standard output; file sizes round ties to even (`1280` bytes is `1.2 KiB`).
- `--style` lists resolve as measured: no list draws `default`; a list naming a component without
  a sign replaces earlier lists, `+`/`-` add and remove; `auto` is `plain` off a terminal; `-n`,
  `-b`, `-p` and `--decorations=never` win over every list.
- The console width is the caller's seam (`TerminalWidth.Resolve`'s `consoleWidth`); without a
  console bat's console library reports 79 columns, measured.
- Character widths come from a hand-written East Asian wide table (`DisplayWidth`), not a package.

## Consequences

The command (BL-111) composes these parts: it resolves components and widths, numbers lines
(`NonblankLineNumbers` for `-b`) and drives one `StylePrinter` per input. Colour is drawn later
by the Themes part around the same layout.
