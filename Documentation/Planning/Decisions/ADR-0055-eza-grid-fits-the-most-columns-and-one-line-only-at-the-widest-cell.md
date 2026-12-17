# ADR-0055 — eza's grid fits the most columns, and one line only when the widest cell fits every slot

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-121)

## Context

`Snip.Eza.Render.UnitLibrary/Grid` lays out eza's `-1`, `-G` (down) and `-x` (across) listings
for a width from `-w`/`--width`, `COLUMNS` or the terminal. eza is EUPL-1.2 (BL-023), so the layout
was worked out only from the pinned eza 0.23.5 binary: names of chosen widths listed with `-w` and
`-x -w` across widths 1 to 80, and `COLUMNS` set to valid, invalid, empty and overflowing values.

## Decision

- **Columns are two spaces apart, each as wide as its widest cell; the last cell of a line is not
  padded.** Lines end with a line feed on every platform.
- **One line only when `n × widest + 2 × (n − 1)` fits.** With actual widths `a.txt big.bin src`
  takes 19 columns, but eza keeps two lines until `-w 25`; nine names that take 37 columns stay on
  two lines until `-w 70`. The rule held for every set measured.
- **Otherwise the most columns from `n − 1` down to 2 whose grid fits, else one column.** Across,
  `c` columns hold `c` cells a row (`aaaaaaaaaa b c d` / `eeeeeeeeee f g h` / `i` at `-x -w 20`,
  though three columns would also give three lines). Down, `c` columns give `ceil(n / c)` lines and
  only the columns those lines fill: thirteen names never take six lines at `-w 21`, though six
  lines would fit. A narrower count is not tried first and stopped at: at `-w 19`, eight names with
  two of width 10 take two lines although three lines do not fit.
- **The width:** `-w` wins and `COLUMNS` is then not read; else `COLUMNS`, read as Rust reads an
  unsigned number (an optional `+`, digits only), and an invalid one ends eza with exit 3 and
  `eza: Value "<v>" not valid for environment variable COLUMNS: <reason>` even under `-1`; else the
  terminal's width; else (a pipe) one name per line. Width 0 leaves every name on its own line.
- **`COLUMNS=18446744073709551615` is a width, not a crash.** eza 0.23.5 aborts on it (exit
  0xC0000409 on Windows); Snip fits everything on one line instead, as any width that large does.
- Cells come with their display width, so the grid depends on neither Names nor Colours.

## Consequences

BL-124 composes the grid with the name and colour parts and calls `GridWidth.Resolve` before choosing
the layout, so an invalid `COLUMNS` fails under `-1` too.
