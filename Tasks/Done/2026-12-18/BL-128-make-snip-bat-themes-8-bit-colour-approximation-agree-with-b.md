---
id: BL-128
title: Make Snip.Bat.Themes' 8-bit colour approximation agree with bat 0.27.0 for every RGB colour
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-109]
touches: [Original/Bat/Snip.Bat.Themes.UnitLibrary/Engine/Ansi256Approximation.cs, Original/Bat/Snip.Bat.Themes.UnitTests/Engine/Ansi256ApproximationTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-128 — Make Snip.Bat.Themes' 8-bit colour approximation agree with bat 0.27.0 for every RGB colour

## Goal

`Ansi256Approximation.FromRgb` in Snip.Bat.Themes gives the same 256-colour palette index bat 0.27.0 writes (`ESC[38;5;Nm`, `COLORTERM` empty) for every 24-bit colour, not just for the 644 of 829 measured colours it matches now.

## Context

ADR-0052: bat uses `ansi256_from_rgb` from the `ansi_colours` crate, which is LGPL-3.0, so its source must not be read (ADR-0003). Its behaviour has to be found by measuring the pinned bat 0.27.0 binary. BL-109 measured it like this: a probe `.sublime-syntax` with one rule per line (`^p123$` gives scope `p123.probe`) and a `.tmTheme` with one item per colour. It built them into a private cache with `bat cache --build --source <dir> --target <dir>` (the target folder must not be called `cache` in the working directory) and ran `BAT_CACHE_PATH=<target> COLORTERM= bat -f --style=plain --theme=<name> file`. Write the probe lines with LF endings. Findings so far: ties between cube levels round up (155 goes to 175, grey 123 goes to 244); red 40 goes to cube level 95 when another channel is large, but `#000028` goes to 16 and `#280000` to 232. No plain nearest-colour metric fits (sRGB, redmean, CIELAB ΔE76/94/2000, linear light). The best is Rec. 709 luminance-weighted sRGB at 644/829, and that is what the code uses now. Look first at how the cube candidate and the grey candidate are each chosen, and only then at how one is picked over the other.

## Acceptance criteria

- [x] `FromRgb` matches bat 0.27.0 on at least 4,000 measured colours, covering every cube and grey boundary and random colours. A table of those measurements is pinned by unit tests in `Ansi256ApproximationTests`.
- [x] ADR-0052 records the algorithm found and how it was measured, and no `ansi_colours` source was read.
- [x] dotnet build is clean, the fast tests are green and `Measure-CodeQuality.ps1 -Library Snip.Bat.Themes.UnitLibrary` passes every gate.

## Notes

- Measured bat 0.27.0 on all 16,777,216 colours (probe syntax and theme per ADR-0052, 3,000 colours per `bat` run). The algorithm found: a cube candidate by per-channel thresholds (red 38/115/155/196/235, green 36/116/154/195/235, blue 35/115/155/195/235), a grey candidate nearest the rounded luminance `(27873 r + 93739 g + 9461 b) / 131073` among black, the ramp and the cube's greys (ties down at 113 and below, up at 123 and above), and the nearer by redmean distance, the grey on a tie. It agrees with bat on every colour (0 mismatches of 16,777,216).
- `Ansi256ApproximationTests` pins 4,087 measured colours plus 18 annotated DataRows. Coverage 100% line and branch; `Measure-CodeQuality.ps1 -Library Snip.Bat.Themes.UnitLibrary` reports 0 failing members.
- ADR-0052 was edited outside `touches` (its criterion requires it); no task in Doing touches it. No `ansi_colours` source was read.

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 98c2636a 2cab3b20 96684f6e.
- 2026-12-18: Algorithm found by exhaustive measurement; FromRgb matches bat 0.27.0 on all 16,777,216 colours.
- 2026-12-18: Doing -> Done. FromRgb matches bat 0.27.0's 8-bit index on all 16,777,216 colours; 4,087 measurements pinned
