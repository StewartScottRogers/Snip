# ADR-0052: bat's 8-bit colour is an independent approximation, because the ansi_colours crate bat uses is LGPL

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-109)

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

`Snip.Bat.Themes` (`Engine/Ansi256Approximation.cs`) picks the palette entry 16 to 255 nearest
by Rec. 709 luminance-weighted squared distance in sRGB, lowest index on a tie: the best fit
measured, and it gives bat's answer for every colour the measured themes use (Monokai Extended's
text `#f8f8f2` is 231). Everything else in the colour writer (24-bit, the `ansi` and `base16`
palette colours with alpha 0, the terminal default with alpha 1, bold, italic, underline and the
order of the codes) is translated from bat's `terminal.rs` and `nu_ansi_term` (both MIT) and
matches bat byte for byte.

Making the 8-bit index exact for every colour, by measuring bat further and without reading
`ansi_colours`' source, is BL-128.

## Consequences

- With 8-bit colour, some theme colours come out one palette entry away from bat's until BL-128
  lands; 24-bit output, the default where the terminal says `truecolor`, is exact.
- No LGPL code is read or carried.
