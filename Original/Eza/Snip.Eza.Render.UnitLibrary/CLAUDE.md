# Snip.Eza.Render.UnitLibrary

Grid, long and one-line layouts, colours and icons. Part of the eza port behind `snip list`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Layout

- `EntryListRenderer` (with `RenderSettings`) is the one entry point: it renders a list of `Rendering/ListedEntry`
  in the one-line, grid, long or grid-details view (`Rendering/EntryLayout`). `EzaCommand` builds the settings
  from the parsed options; nothing here references `Snip.Eza.Options`.
- `Colours/` themes, `LS_COLORS`/`EZA_COLORS` and `--color-scale`; `Names/` the name cell (icons, `-F`, quoting,
  hyperlinks); `Grid/` the one-line and grid layouts; `Long/` the long and grid-details layouts over styled cells;
  `Rendering/` paints the long view's cells (`LongCells`, `PermissionsCell`) and joins styled spans (`PaintedSpans`).
- Every colour and layout byte is measured (the few exceptions are named in the ADRs) from the pinned eza 0.23.5 binary (Windows x64, and the Linux x86_64
  release under WSL for Unix-only columns), never from eza's source (EUPL-1.2). ADR-0054, 0055, 0061, 0068, 0071,
  0076, 0077 and 0334 (control characters in names) record what was measured.
- At a terminal (`NameSettings.OutputIsTerminal`, never "there are colours") C1 controls are escaped too (ADR-0415). Text from
  the disk or an argument that reaches standard output by a new path goes through `ControlCharacters`.
