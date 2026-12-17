# ADR-0049: eza's colours are a key-to-style table written with eza's infix escapes

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-125)

## Context

`Snip.Eza.Render` must colour names and cells as eza 0.23.5 does, decide when to colour
(`--color`, `NO_COLOR`), and let `LS_COLORS` and `EZA_COLORS` (BL-126) overlay the default theme.
eza is EUPL-1.2, so everything here comes from the pinned binary and `eza_colors(5)`, never its
source. Measured on Windows x64 and Linux x64 (WSL), the long view does not write one escape per
span: between adjacent spans it writes only the codes that change while nothing is switched off
(`ESC[1;33mrESC[31mwESC[4;32mx`), and otherwise `ESC[0m` and the whole next prefix
(`ESC[4;32mxESC[0mESC[33mr`).

## Decision

- A style is a structured `AnsiStyle` (attributes, background, foreground), not an escape string,
  so `AnsiStyle.Infix` can write eza's between-span escapes. The prefix lists attributes in code
  order, then the background, then the foreground (measured with `EZA_COLORS="di=33;43;4;1;..."`).
- `EzaTheme` is a mutable table from `eza_colors(5)` keys to styles; `CreateDefault` holds every
  measured default, and a key it does not set reads plain. Overlays set keys through the indexer,
  without editing the theme's files.
- `FileClassifier` holds the build names, the `readme` prefix, the temporary-name rules and the
  extension table measured from about 700 candidate names. The precedence is measured:
  `readme`/build names, then temporary names, then the extension (any case, even `.png`); an
  executable regular file is `ex` whatever its class.
- `ColourChoice` takes `--color`, `NO_COLOR` and whether stdout is a terminal as parameters:
  `always` and `never` win; `auto` colours a terminal only while `NO_COLOR` is unset (set to
  anything, the empty string included, it turns colours off).

## Consequences

- Keys the default leaves plain or that could not be measured here (`sp`, `xa`, `bl`, the Git,
  SELinux and BSD flag keys, `ic`) take a style only from an overlay until a task measures them.
- Windows' attribute column colours (its `-` type character in `xx`) are for the long-view task to
  measure and map onto these keys.
