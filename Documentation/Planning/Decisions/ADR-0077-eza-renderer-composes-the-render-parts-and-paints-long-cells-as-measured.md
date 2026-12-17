# ADR-0077: eza's renderer composes the render parts and paints the long view's cells as measured

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-124)

## Context

`Snip.Eza.Render` had its parts - colours (`Colours/`), names (`Names/`), grid and one-line layouts
(`Grid/`) and the long and grid-details layouts (`Long/`, which takes already-styled cells) - but nothing
that turned a list of entries into eza's bytes, and nothing that painted the long view's columns. eza is
EUPL-1.2, so the colours of each column were measured only from the pinned eza 0.23.5 binaries: the
Windows x64 release on a three-entry fixture, and the Linux x86_64 release under WSL Ubuntu for the
Unix-only columns, with `EZA_COLORS` setting every key to a distinct 256-colour code to tell them apart.

## Decision

- One entry point, `EntryListRenderer(RenderSettings, TimeProvider).Render(IReadOnlyList<ListedEntry>)`.
  `RenderSettings` carries the options as plain values (layout, `NameSettings`, direction, `-G` with
  `-l`, width, `ColourScheme` or none, `ColourScale` or none, columns, header, Windows, size format,
  time style, numeric owners, running user and groups); no reference to `Snip.Eza.Options`.
  `ListedEntry` pairs an `EntryName` with its `EntryMetadata`; the Git and security context cells are
  supplied by the caller, since the Git part is separate.
- Names are painted by `NameCell` with `ColourScheme.FileNameStyle`; the one-line and grid views go
  through `GridOutput`, the long view through `LongOutput`, the header underlined only when colouring.
- Long cells, measured: a size is painted whole in its magnitude's number style (`nb`, `nk`, `nm`, ...;
  the unit keys never show), the magnitude counted in 1,000s for the decimal format and in 1,024s for
  `-b` and `-B` (1,000 bytes is `nb` under `-B`); `-` in size or blocks is `xx`; a device size is
  `df` major, `xx` comma, `ds` minor; a date is `da` (or the colour scale's shade); octal is `oc`; links
  `lc`, or `lm` for a file with several; user `uu`/`uR`/`un` and group `gu`/`gR`/`gn`; flags and
  security context uncoloured. The inode's `in` is taken from eza_colors(5).
- Permissions, measured, joined with `AnsiStyle.Infix` between characters and one reset at the end.
  Windows: the kind character is `xx` for a file and the kind's style otherwise; `a` uncoloured,
  `r` `ur`, `h` `su`, `s` `sf`, `-` `xx`. Unix: the kind character is uncoloured for a file and the
  kind's style otherwise; `r`/`w`/`x` per triplet (`ue` for a non-file's user execute); a file's user `s`
  is `su`, and every other `s`, `S`, `t`, `T` is `sf` - not the per-kind rule eza_colors(5) describes.

## Consequences

`EzaCommand` (BL-097) builds `RenderSettings` from the parsed options and calls one method per listing.
A custom `hd` header colour is not applied yet: `LongTable` underlines the header with a fixed escape.
