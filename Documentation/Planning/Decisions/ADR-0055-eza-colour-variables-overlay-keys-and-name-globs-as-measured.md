# ADR-0055: eza's colour variables overlay keys and name globs as measured

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-126)

## Context

`LS_COLORS` and `EZA_COLORS` (and `EXA_COLORS` when `EZA_COLORS` is unset) overlay eza's default
theme (ADR-0054). eza is EUPL-1.2, so the rules come only from `eza_colors(5)` and from running the
pinned eza 0.23.5 binary on Windows x64. Several measured behaviours differ from the manual: `reset`
does not "highlight nothing", `ic` is not a key, and malformed codes are skipped one by one.

## Decision

- `Snip.Eza.Render.Colours.Environment` takes the variables' values as plain strings (no reference
  to `Snip.Eza.Options`) and builds a `ColourScheme`: the theme the keys set, plus an ordered list of
  name globs.
- Keys: `LS_COLORS` knows only `di ex fi pi so bd cd ln or`; `EZA_COLORS` knows every key
  `eza_colors(5)` lists except `ic`, with `sn` and `sb` setting all five size number and unit keys.
  Any other key (`ur` in `LS_COLORS`, `ic`, `DI`) is a glob. `LS_COLORS` applies first, so
  `EZA_COLORS` wins; within the globs the last match wins.
- An entry with no `=`, more than one `=`, or an empty value is ignored; a value with no usable
  code is plain. Values are read by `SgrValueParser` (each code a 0-255 number in digits, unknown
  numbers skipped, `38;5;n`, `38;2;r;g;b` and their `48` forms with their measured consumption).
- Globs (`NameGlob`) are matched case-sensitively against the name alone with the measured syntax
  (`?`, `*`, `[...]`, `[!...]`, `**` only as a whole component, no escape, no braces); a pattern eza
  rejects drops its entry.
- Globs colour regular files only and win over file classes and `fi`; directories (and every other
  kind) keep their kind's key. An executable file keeps `ex`: Windows eza marks nothing executable,
  so this was not measurable; it follows the measured rule that the kind key wins for directories.
- `reset` as the exact first entry of `EZA_COLORS` (or `EXA_COLORS`) turns off colouring by file
  class (even `reset:sc=31` leaves source code in `fi`), but every key keeps its default style:
  measured, `di`, `hd`, `da`, `xx` and the size keys still colour after `reset`.

## Consequences

- The long-view and grid renderers take a `ColourScheme` rather than a bare `EzaTheme` once they
  read the environment; `ColourScheme.FileNameStyle` replaces `EzaTheme.FileNameStyle` for names.
- The executable-versus-glob order should be re-measured on Linux when a lane can run the Linux
  binary; a difference there is a fix in `ColourScheme.FileNameStyle` alone.
