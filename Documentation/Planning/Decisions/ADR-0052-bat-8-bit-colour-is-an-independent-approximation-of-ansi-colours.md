# ADR-0052: bat's 8-bit colour is an independent approximation, because the ansi_colours crate bat uses is LGPL

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-109; algorithm found by measurement in BL-128, 2026-12-18)

## Context

With `COLORTERM` neither `truecolor` nor `24bit`, bat 0.27.0 writes a theme colour as an index of
the 256-colour palette (`ESC[38;5;Nm`). bat gets that index from `ansi256_from_rgb` in the
`ansi_colours` crate, which is licensed LGPL-3.0, not MIT or Apache-2.0. Translating its source
into Snip would make that part of Snip a derivative of LGPL code, so under ADR-0003 its source is
not read. Its documentation says only that it "uses a formula which should be fast enough and
accurate enough" and that it usually skips palette entries 0 to 15; it names no colour space or
distance.

BL-109 measured bat 0.27.0 on 829 colours (a 7-level grid, a grey ramp and 400 random colours)
through a probe syntax and theme built with `bat cache --build`. Plain nearest-colour searches
over entries 16 to 255 agree with bat on: sRGB Euclidean 626, redmean 627, CIELAB ΔE76 509,
ΔE94 536, CIEDE2000 529, linear-light Euclidean 549, and Rec. 709 luminance-weighted sRGB 644.
None is exact: bat sends red 40 to cube level 95 next to a large channel, but `#000028` to 16.

## Decision

`Snip.Bat.Themes` (`Engine/Ansi256Approximation.cs`) chooses the 8-bit index with an algorithm found
only by measuring bat 0.27.0 (BL-128). No `ansi_colours` source was read. The algorithm agrees with
bat on every one of the 16,777,216 24-bit colours.

1. **Cube candidate**, channel by channel. Each channel takes cube level 0, 95, 135, 175, 215 or 255
   by thresholds that differ slightly per channel: red 38, 115, 155, 196, 235; green 36, 116, 154,
   195, 235; blue 35, 115, 155, 195, 235 (a value at a threshold takes the higher level).
2. **Grey candidate**, by luminance. The luminance is `(27873 r + 93739 g + 9461 b) / 131073`,
   rounded half up to an integer (within 0.0001 of Rec. 709's 0.2126, 0.7152 and 0.0722;
   these exact integers are ones that fit every measurement). The candidate is the grey shade nearest that luminance, among
   black (16), the 24-step ramp (232 to 255, 8 to 238) and the cube's own greys (59, 102, 145, 188,
   231: 95 to 255). Where two shades are equally near, the darker wins at luminance 113 and below
   and the lighter at 123 and above (no tie falls between).
3. **Pick** the candidate nearer by the "redmean" distance,
   `(2 + r̄/256) Δr² + 4 Δg² + (2 + (255 - r̄)/256) Δb²` with `r̄` the mean of the two reds
   (computed exactly in integers, times 512); the grey candidate wins a tie.

Everything else in the colour writer (24-bit, the `ansi` and `base16` palette colours with alpha 0,
the terminal default with alpha 1, bold, italic, underline and the order of the codes) is translated
from bat's `terminal.rs` and `nu_ansi_term` (both MIT) and matches bat byte for byte.

### How it was measured

A probe `.sublime-syntax` gives each line `pN` its own scope `pN.probe`, and a probe `.tmTheme`
gives each scope one foreground colour. `bat cache --build --source <dir> --target <dir>` builds
them into a private cache, and `BAT_CACHE_PATH=<target> COLORTERM= bat -f --style=plain
--theme=probe` prints each line as `ESC[38;5;Nm`. Batches of 3,000 colours covered single-channel
sweeps in 432 contexts, a step-5 grid and random colours; that showed the two candidates, the
per-channel thresholds and the redmean pick. Then all 16,777,216 colours were measured (256 runs of
65,536) and the luminance weights were fitted to them. `Ansi256ApproximationTests` pins 4,087 of
those measurements: the neutral greys, both sides of every cube threshold in each channel in 16
contexts, both sides of the grey-shade luminance boundaries, equal and near-equal redmean distances,
and random colours.

## Consequences

- 8-bit output matches bat 0.27.0 for every theme colour, as 24-bit output already did.
- No LGPL code is read or carried: the algorithm is described from measurement only, so the
  thresholds and weights are measured facts, not names or structure taken from the crate.