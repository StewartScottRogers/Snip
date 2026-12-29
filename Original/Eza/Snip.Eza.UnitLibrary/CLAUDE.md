# Snip.Eza.UnitLibrary

`snip list`: the eza port's command (https://github.com/eza-community/eza). Wiring only: it composes the Eza part libraries beside it and returns eza's own exit codes. Packed as `Snippy.Eza`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Licence and attribution

eza 0.23.5 is under the European Union Public Licence 1.2 (EUPL-1.2), confirmed on 2026-12-17 from `LICENSE.txt`, `Cargo.toml` (`license = "EUPL-1.2"`) and the SPDX headers at tag v0.23.5 (ADR-0003). Its `LICENSES/` folder also holds MIT (code kept from exa) and CC-BY-4.0 (documentation). Evidence in `Documentation/Product/Upstreams/Eza.md`.

**The port may not read eza's source** (nor exa's), at any tag, in any Eza library: the EUPL-1.2 is copyleft, and a translation would be a derivative work Snip's MIT licence cannot carry. `Snip.Eza` is an independent reimplementation written only from the pinned eza 0.23.5 binary's observed behaviour and eza's documentation (`eza --help`, `man/eza.1.md`, `man/eza_colors.5.md`, `man/eza_colors-explanation.5.md`, `README.md`). Copy no source, comments or tables of icons or colours out of eza's repository; measure them from the binary instead.

The texts `snip list` prints are Snip's own words too (ADR-0275): never copy a sentence out of eza's help, man pages or messages, and never word one after
them. clap's and Rust's error messages are not eza's and stay exact.

Snip ships no eza code, so it ships no eza licence text. The attribution it carries is the upstream's name and link only:

> snip list follows the command line of eza (https://github.com/eza-community/eza), an independent reimplementation; eza is licensed under the EUPL-1.2.

## Oracle

The pinned eza 0.23.5 binary (`Get-UpstreamBinaries.ps1`; none is published for macOS). When standard input is not a terminal and no FILE is given, eza reads file names from standard input, so differential cases always name their paths.

## Layout

- `EzaCommand` takes a host's `NoStandardInputReader` as a terminal, so `list` without a FILE lists `.` (ADR-0583). It parses through `Snip.Eza.Options`, answers `--help` (`SnipListHelpText` in `Snip.Eza.Options`) and `--version`, builds `Settings/EzaSettings`
  (`EzaSettingsBuilder`: exit 3 for `-T -aa`, an invalid `COLUMNS` or `EZA_ICON_SPACING`) and lists through `Listing/EzaListingWriter`.
- `Listing/` resolves the FILE arguments (or the names on standard input), reports one that cannot be read
  (`EzaFileError`, exit 2), lists files then directories, recursions and trees, and prints rows through
  `EzaRowRenderer`, which adds a tree's branches (`xx`) or a FILE's parent (`lp`) before each name cell.
- `Listing/EzaReadFailures` writes what eza writes for a directory that cannot be read; a tree draws the reason through
  `EzaRowDetails` (ADR-0225).
- `Listing/EzaEntryReader` reads what an entry is sorted and printed by (`-X`, `--total-size`, extended attributes) and
  `Listing/EzaRowDetails` adds what follows its name (`-M`) or stands below it (`-@`): ADR-0216.
- `EzaHost` holds every outside seam (environment, terminal, clock, metadata, link target, attribute, mount and running user readers, platform); tests inject their
  own and run over a temporary directory. `EzaConsole` is the only code excluded from
  coverage.
- What stands before a name (a tree's branches, a FILE's parent) and a link's target are part of `EntryName`, so
  `Snip.Eza.Render` paints the whole cell; `Listing/EzaListedEntries` fills in the target and the resolved path (ADR-0237).
- On Windows the paths of `--absolute` and `--hyperlink` come from `Listing/EzaWindowsPath`, not `Path.GetFullPath` (ADR-0493).
- Off Windows a path is bytes (ADR-0423): open files through `Snip.UnixPaths`, join paths with `EzaEntry.NameInDirectory`, and print through
  `EzaPathText.Shown`. The git library reads through .NET, so `EzaGitRepositories` never gives it a directory that is not UTF-8.
- Every rule is measured from the pinned binary (BL-097). Plain output matches eza byte for byte, but for the texts of ADR-0275; `--code` and `--loc` count
  through `Snip.Eza.Code`. The git columns and `--git-ignore` read only the
  repositories the FILE arguments are in (`Listing/EzaGit*`, ADR-0203, ADR-0326). What is still approximate or unported is filed as BL-291.
