# ADR-0066: eza's --color-scale shades in Oklab as measured

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-127)

## Context

`--color-scale` (`all`, `age`, `size`) and `--color-scale-mode` (`gradient`, the default, or `fixed`) colour
the size and date cells of a long listing, and `EZA_MIN_LUMINANCE` changes the gradient. `eza_colors(5)`
says only that the gradient depends on where a value falls in the listing's range. eza is EUPL-1.2, so the
formula below was worked out only from the pinned eza 0.23.5 binary on Windows x64: files of known sizes
and ages listed with each mode, each foreground colour (`EZA_COLORS=nb=...`) and each luminance, and a
model fitted until every measured escape matched.

## Decision

- `Snip.Eza.Render.Colours.Scale` takes the fields, the mode, the luminance and the `ColourScheme` as
  plain parameters (no reference to `Snip.Eza.Options`).
- Position: `(value - smallest) / (largest - smallest)` over the listing, 1 when every value is the same;
  for age the newest is 1.
- Gradient: the style's foreground becomes `38;2;r;g;b`, its attributes and background kept; a style with
  no foreground is left as it is. The foreground's colour is read as linear RGB (no sRGB decoding), taken
  to Oklab, given the lightness `min + (1 - min) * e^(-4 * (1 - position))` clamped to 0..1 with `a` and
  `b` kept, and taken back through Oklab's inverse and the sRGB transfer, each channel clamped to 0..1
  and rounded to a byte. Base colours: red, green, yellow, blue and cyan (30s or 90s) are full-intensity
  primaries, purple is (0.5, 0, 0.5) (fitted: it alone matches `196;24;195` at position 0.7), a 24-bit
  colour is its bytes over 255, and every other colour (black, white, bright black or white, any
  256-colour index) has no hue, so it shades to grey.
- Size, gradient: the whole cell, number and unit, takes the magnitude's number key (`nb` to `nt`),
  shaded. Size, fixed: the number takes its number key and the unit its unit key only when a colour
  variable set that key (`sn` and `sb` count), and otherwise bold green (`1;32`) and green (`32`) — the
  default theme's per-magnitude styles do not apply in fixed mode. Age, gradient: `da` shaded. Age,
  fixed, or a field `--color-scale` does not name: the theme's own style.
- `EZA_MIN_LUMINANCE`: a whole number from -100 to 100 with an optional sign (`+60`, `060`) is that many
  hundredths; anything else (empty, `abc`, `150`, `60.5`, surrounding spaces) is the default 40.
- Arithmetic is in `double`; it reproduces every measured escape, including the clipped ones.

## Consequences

- `ColourScheme` gains `SetsKey`, which fixed mode needs to tell a key a variable set from a default.
- The command that lays out a long listing computes the range over the entries it lists and asks
  `ColourScale` for each size and date cell.
