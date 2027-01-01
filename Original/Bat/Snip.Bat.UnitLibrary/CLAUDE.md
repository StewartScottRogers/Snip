# Snip.Bat.UnitLibrary

`snip view`: the bat port's command (https://github.com/sharkdp/bat). Wiring only: it composes the Bat part libraries beside it and returns bat's own exit codes. Packed as `Snippy.Bat`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Licence and attribution

bat is dual-licensed, MIT or Apache-2.0 at the user's option, confirmed from `NOTICE`, `LICENSE-MIT`, `LICENSE-APACHE` and `Cargo.toml` (`license = "MIT OR Apache-2.0"`) at tag v0.27.0 (ADR-0003). Snip takes bat under the **MIT** licence, the same as Snip's own code. **The port may read bat's own source** (Rust, `src/` and `build/`) and translate it to C#; evidence in `Documentation/Product/Upstreams/Bat.md`.

Whatever ships code derived from bat must carry this notice, followed by the full permission text of bat's `LICENSE-MIT`:

> Copyright (c) 2018-2023 bat-developers (https://github.com/sharkdp/bat).

Terminal colour-scheme detection (`ColourSchemes/`, and `TerminalColour` and `TerminalColourAnswers` in `Snip.Bat.Themes`) is translated from the terminal-colorsaurus 1.0.3 and xterm-color 1.0.2 crates, both MIT, and carries their notice:

> Copyright (c) 2024 Tau Gärtli

`Pager/Builtin/` is translated from the minus 5.7.2 crate (MIT). `Wildcards/` is translated from the wild 2.2.1 and glob 0.3.3 crates (MIT). `Diagnostics/` is translated from the bugreport 0.6.0, shell-escape 0.1.5 and sysinfo 0.33.1 crates (MIT). Each crate's licence is a file in `Assets/Crates`, which
`BatAcknowledgements` prints: add one with every crate translated.

bat's bundled syntax definitions and themes (`assets/syntaxes`, `assets/themes`, 94 Git submodules at v0.27.0) are **not** bat's code: each is a third-party work under its own licence. A syntax definition or theme may be read or bundled only after its own licence is recorded, one row each in `Documentation/Product/Upstreams/Bat.md`, and each one Snip ships adds its notice to Snip's acknowledgements, as `bat --acknowledgements` does (ADR-0044).

## Scope

bat with its output piped (ADR-0044) and at a terminal, where it pages, colours and decorates by itself (ADR-0319). bat exits 0 on success, 1 on a runtime error (`[bat error]: ...` on stderr, the files before it still printed) and 2 on a command-line error (clap's message and usage).

## Wiring (ADR-0134)

- `BatCommand` parses with `BatOptionsParser`, then `BatRun` follows main.rs's order: `--version`, help, `--diagnostic`, `--completion`, the inputs (`BatInput`), the settings (`BatSettings`, app.rs's `config`), the listings, then `BatController` (controller.rs) with `SimpleBatPrinter` or `DecoratedBatPrinter` (printer.rs).
- Everything outside the process comes through `BatSystem`; unit tests use `BatTestSystem`'s fakes. Only `DiskBatFiles`, `BatSystem.ForThisProcess`, `SystemPagerProcesses` and `SystemBatTerminal` touch the disk, environment, child processes and terminal.
- `TerminalState` is all that the automatic choices depend on besides the options; `BatRun` asks once. Its output is a terminal only for the process's own
  `Console.Out`, so the API and the MCP server never page (ADR-0319).
- A runtime error is a `BatErrorException` (exit 1); a feature not ported yet is a `BatNotYetPortedException` (exit 2).
- `ContentLines` reads each line when it is asked for (ADR-0432): never collect the lines of standard input, which may have no end.
- `StandardInputBytes` reads standard input and `StandardOutputBytes` writes undecorated content, both as bytes (ADR-0426). Never pass content through a string on the way to
  `SimpleBatPrinter`: bytes that are not UTF-8 would be lost.
- `BatPrinterFactory` picks the printer. A decorated line goes `LinePreparation` (tabs, `-A`, escapes) → `LineHighlighter` (syntax and theme runs) → `LinePainter` (`StyledLine`, `-H`, the input's `ActiveAnsiAttributes` again) → `StylePrinter` (Snip.Bat.Decorations: wrapping, panels, grid). Change the step that owns the behaviour (ADR-0190).
- `BatRun.PrintInputs` is main.rs's `run_controller`: it writes the `TerminalTitle` (`--set-terminal-title`) to standard output, not to the pager, whenever paging is not never.
- `BatAssets` holds a run's syntaxes, linked and not, its themes and bat's builtin mapping rules: `BuiltIn`, or `Load` with the user's own from the cache (ADR-0355). `BatRun` loads it once the settings are known; `BatHelp` and `BatThemeListing` print those options' text, coloured through a `BatController` of their own.
  `BatLanguageTable` lays out `--list-languages` once decorations or colour are on; `BatRun` prints it as an input.
- `Pager/` (ADR-0198): `PagedOutput` sends the inputs, the listings and the help to the pager. `BatPager`, `PagerProgramSearch` and `PagerCommandLine` build the command line without starting anything; `PagerProcessStart` makes the start of a found program (ADR-0380), only `SystemPagerProcesses` starts it, and `BatPagerDifferentialTests` runs it.
- `Pager/Builtin/` (ADR-0535) is bat's builtin pager, translated from minus 5.7.2 (MIT): `BuiltinPager` owns the terminal and the thread that
  prints, `PagerView` what is shown, `PagerKeyBindings` the keys. It asks `SideEffectGate` before it opens the terminal, and gives the
  terminal back on every way out. Text is printed to it as it arrives: never collect it first.
- `ColourSchemes/` (ADR-0217): `BatThemeChoice` chooses the run's theme; under `--theme=auto`
  `TerminalColourSchemeDetector` asks the terminal, at most once and only when the theme shows. It must never lose what the
  user types: read input only where it can be put back, or once the terminal answers. On macOS `--theme=auto:system` reads
  the appearance through `MacAppearance` instead (ADR-0539); the preferences file is untrusted, so keep its readers bounded.
- `Wildcards/` (ADR-0433): on Windows, and for the snip executable only, `BatCommand` parses what `BatWindowsArguments` makes of the raw command line: wild's and
  glob's rules, except that a match never becomes an option, standard input or the subcommand. Keep that. Only `DiskWildcardFiles` touches the disk.
- `UserFiles/`, `Cache/` and `Diagnostics/` (ADR-0239): `ConfigFileGenerator`, `BatCacheRun` and `BatDiagnosticReport` go through the `IBatUserFiles` seam;
  only `DiskBatUserFiles` changes the disk. Never run `--generate-config-file` or `cache --build` or `--clear`, of snip or bat, against the real profile, nor any run without `BAT_CONFIG_DIR` and `BAT_CACHE_PATH` where custom files may be: tests use a fake or a temporary directory.
- `Cache/` (ADR-0355): `CustomAssetsBuilder` reads and checks the sources, then writes `snip-assets.bin` under a new name and moves it into place. `CustomAssetsFile` replaces and
  deletes only a file that starts with the format's mark, never a link. `CustomAssetsFormat` is plain counted text with limits: add to it by raising `Number`, and never read a type's name from it.
- `BatAcknowledgements.Text` builds the licence notices from the texts embedded beside the assets.
- `Assets/` holds bat's own help texts, completion scripts and default config file as the pinned binary printed them, LF line endings. Measure again before changing one.

## Side effects

Everything that writes a file or starts a program asks `SideEffectGate` (`Snip.SideEffects`) first, because the MCP server refuses
both (ADR-0213).
