# ADR-0056 — bat's themes are embedded as bat's build leaves them, and chosen with no terminal to ask

- **Status:** Accepted; DarkNeon left out since ADR-0271
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-110)

## Context

`Snip.Bat.Themes` must embed every theme Bat.md marks Embed yes (BL-105, ADR-0048) and choose one as
bat 0.27.0 does (`src/theme.rs`, `HighlightingAssets::get_theme` in `src/assets.rs`). bat builds its
theme set with `assets/create.sh`: it applies `assets/patches/*.patch` to the submodules, then
syntect's `ThemeSet::add_from_folder` loads every `*.tmTheme` under `assets/themes`, walking in file
name order and keying each theme by its file stem, so a later file of the same stem replaces an
earlier one. Measured with the pinned bat 0.27.0 on 2026-12-17: `--list-themes` piped prints 27 names;
`--theme=OneHalfDark` colours a JSON key as a string, not as storage, so the `OneHalfDark.tmTheme.patch`
bat applies to `onehalf/sublimetext/` is overridden by the unpatched `onehalf/vscode/onehalf-dark/themes/`
copy the walk reaches later.

## Decision

- **Embed the files bat's build ends up with, already patched.** Each theme is one file under
  `Assets/Themes/<name>.tmTheme`, fetched from its submodule's pinned commit: the last file of each stem
  in syntect's walk order (`onehalf`'s `vscode/onehalf-*/themes/` copies, `zenburn`'s root file), with
  bat's patches applied where they take effect (`1337`, `Monokai Extended`, `TwoDark`). They are
  `EmbeddedResource`s, read with `GetManifestResourceStream` (AOT-safe), and their notices are one
  `Assets/Acknowledgements.txt` resource.
- **No colour scheme is ever detected.** Snip's bat runs with standard output not a terminal
  (ADR-0044), so `auto` does not ask and `auto:always` has no terminal to answer (measured: no warning,
  the default). `auto:system` warns `Theme 'auto:system' is only supported on macOS, using default.`
  on every platform, each time a theme is chosen (bat prints it twice for `--list-themes`); macOS's
  answer from the system preferences is later work with the terminal detection.
- **`BAT_THEME`, `BAT_THEME_DARK` and `BAT_THEME_LIGHT` are the options' fallbacks**, as bat puts them
  before the command line as `--theme=<value>` and the like.
- **Nord's comment before its XML declaration** is read by dropping the declaration before parsing,
  since `XmlReader` refuses a declaration that is not first and syntect's reader does not.

## Consequences

- The coloured `--list-themes` (each theme's name and a highlighted Rust sample) needs the syntax
  highlighter and is left to the command hub's task; `ThemeListing` writes the uncoloured forms.
- A theme refresh means fetching the files again and applying the patches the same way.
