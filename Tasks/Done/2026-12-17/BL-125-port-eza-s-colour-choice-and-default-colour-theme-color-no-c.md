---
id: BL-125
title: Port eza's colour choice and default colour theme (--color, NO_COLOR, file kinds and classes, cell styles) into Snip.Eza.Render
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-092]
touches: [Original/Eza/Snip.Eza.Render.UnitLibrary/Colours/Theme, Original/Eza/Snip.Eza.Render.UnitTests/Colours/Theme, Original/Eza/Snip.Eza.Render.UnitLibrary/Snip.Eza.Render.UnitLibrary.csproj]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-125 — Port eza's colour choice and default colour theme (--color, NO_COLOR, file kinds and classes, cell styles) into Snip.Eza.Render

## Goal

Snip.Eza.Render.UnitLibrary/Colours/Theme decides whether to colour (--color, NO_COLOR) and holds eza 0.23.5's default theme: the ANSI escape for each entry kind, file class (by name and extension), and the permissions, size, date, user and group cells.

## Context

Split from BL-120 (first of three: BL-125 theme, BL-126 LS_COLORS/EZA_COLORS, BL-127 --color-scale). eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md, BL-023): never read eza's or exa's source; work only from the pinned eza 0.23.5 binary's behaviour and its documentation (eza --help, man/eza.1.md, man/eza_colors.5.md). The binary decides the right answer (ADR-0002); measure before pinning output. BCL only. Take settings as plain constructor or method parameters (no reference to Snip.Eza.Options). Add the Snip.Eza.Metadata project reference to the csproj (EntryKind, EntryMetadata) for the sibling parts. Design the theme as a mutable or replaceable key-to-style table (eza_colors(5) key names, e.g. di, ex, ur, sn, da) so BL-126 can overlay LS_COLORS and EZA_COLORS on it without editing Theme files.

Measured by BL-120's run on Windows (eza 0.23.5, `-1 -a --color=always`): directory ESC[1;34m; Cargo.toml, Makefile, README.md ESC[1;4;33m; main.rs, x.c ESC[1;33m; x.png, x.jpg ESC[35m; x.mp4 ESC[1;35m; x.mp3 ESC[36m; x.flac ESC[1;36m; x.zip, x.gz, x.iso ESC[31m; x.pdf, x.doc, x.key ESC[32m; x.asc, x.gpg, x.pem ESC[1;32m; x.o, x.class, x.pyc ESC[33m; x.tmp, x.bak, x.swp, x~ ESC[2m; uncoloured: a.txt, INSTALL, .hidden, x.csv, x.exe, x.json, x.lock, x.md, x.sh, x.sqlite, x.toml, x.ttf. Each coloured name ends ESC[0m. Size column (`-l --no-time --no-user --no-permissions`): bytes number ESC[32m, k ESC[1;32m, M ESC[33m, G ESC[31m, the whole cell in one escape (e.g. ESC[1;32m1.0kESC[0m). Measure every extension class in full with a broad candidate list run through the binary.

## Acceptance criteria

- [x] --color (always, auto, never) and NO_COLOR decide whether to colour as eza 0.23.5 does (--color wins over NO_COLOR; auto colours only a terminal), pinned by unit tests.
- [x] The default theme gives the measured escapes for every entry kind, every file class eza 0.23.5 colours by name or extension, and the permissions, size, date, user and group cells, pinned by unit tests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Render.UnitLibrary passes every gate.

## Notes

- Done in Original/Eza/Snip.Eza.Render.UnitLibrary/Colours/Theme: `ColourWhen` + `ColourChoice.ShouldColour(when, NO_COLOR value, isTerminal)`; `AnsiStyle` (attributes, background, foreground; `Prefix`, `Paint`, `Infix`, internal `FromCodes`); `FileClass` + `FileClassifier.Classify(name)`; `EzaTheme` (mutable key-to-style table, `CreateDefault`, `FileNameStyle`, `KindStyle`, `UserExecuteStyle`, `SpecialBitStyle`, `SizeNumberStyle`/`SizeUnitStyle` by magnitude, `UserStyle`, `GroupStyle`, `LinkCountStyle`). Decision recorded in ADR-0054. The csproj now references Snip.Eza.Metadata.
- Measured eza 0.23.5 on Windows (pinned eza.exe) and on Linux x64 under WSL (the pinned v0.23.5 linux-musl release asset), because Windows eza shows no Unix permissions, users or groups. Names: about 700 candidates; precedence readme-prefix/build names > temp names (`~` suffix, `#..#`) > extension (case-insensitive, `.png` counts); an executable file is `ex` whatever its class.
- Cells measured: permission bits (ur 1;33, uw 1;31, ux 1;4;32 on regular files, ue 1;32 on other kinds, gr/tr 33, gw/tw 31, gx/tx 32, su/sf 35, `-` xx 1;90), kinds (di 1;34, ex 1;32, pi 33, so 1;31, bd/cd 1;33, ln 36, broken arrow `or` 31 + `bO` 4), sizes (nb 32, nk 1;32, nm 33, ng 31, nt 35; unit same), df 1;32, ds 32, uu/gu 1;33, root and others plain, lc 1;31, lm 43;31, da 34, in 35, oc 35, hd 4, lp 36, mp 1;4;34, cc 31. eza writes only changed codes between adjacent spans (bold carries over) unless something is switched off - `AnsiStyle.Infix` reproduces it and two tests rebuild measured permission cells byte for byte.
- `--color` behaviour: always wins over NO_COLOR; never colours nothing; auto colours a terminal only while NO_COLOR is unset (empty and `0` also turn it off). Parsing `--color` (and `--color=` erroring) is Snip.Eza.Options' job.
- Not measured here (left plain until an overlay sets them): sp, xa, bl, Git keys, SELinux keys, ff, ic. Windows attribute-column colours (`-` type char 1;90, `l` 33) are for BL-123's long view to map.
- Platform: every test is pure string logic, no file system or OS dependency, so it holds on Linux and macOS CI.
- Gates: dotnet build clean; fast tests green; Measure-CodeQuality -Library Snip.Eza.Render.UnitLibrary: 100% line, 100% branch, worst CRAP 10, 0 failing members.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: b951c80e ef6a33cc 4ecbba08.
- 2026-12-17: Doing -> Done. Snip.Eza.Render decides --color/NO_COLOR and holds eza 0.23.5's measured default theme (kinds, file classes, permission, size, date, user, group cells)
