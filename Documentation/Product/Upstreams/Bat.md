# bat (`snip view`)

Upstream: <https://github.com/sharkdp/bat>, pinned at v0.27.0 in `UpstreamVersions.json`.

## Licence

bat is dual-licensed, MIT or Apache-2.0 at the user's option, confirmed at tag v0.27.0 on
2026-12-17 (fetched with `gh api`) from:

- `NOTICE`: "Copyright (c) 2018-2021 bat-developers (https://github.com/sharkdp/bat). bat is made
  available under the terms of either the MIT License or the Apache License 2.0, at your option."
- `LICENSE-MIT`: "Copyright (c) 2018-2023 bat-developers (https://github.com/sharkdp/bat).",
  followed by the standard MIT permission and warranty text.
- `LICENSE-APACHE`: the Apache License, Version 2.0.
- `Cargo.toml`: `license = "MIT OR Apache-2.0"`.

GitHub's detection names only Apache-2.0 (it reads one licence file). Snip takes bat under the
MIT licence, the same licence as Snip's own code. The attribution this requires is in
`Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md`.

### Bundled syntaxes and themes

bat's `assets/syntaxes` and `assets/themes` hold 94 Git submodules at v0.27.0 (`.gitmodules`):
Sublime Text syntax definitions and TextMate themes by third parties, each under its own licence,
plus `assets/patches` applied to some of them. bat ships their notices in
`assets/acknowledgements.bin`; `bat --acknowledgements` prints them (4,332 lines, measured). These
files are not covered by bat's licence. ADR-0044: each one is read or bundled only after its own
licence is recorded in a table here, by the task that imports it.

## How the port is made

**The port may read bat's own source** (Rust, `src/` and `build/`) and translate it to C#.
ADR-0003 asks for the licence to be confirmed first, and it is, above. The bat 0.27.0 binary, not
the source, decides what the correct output and exit codes are (ADR-0002).

The first port is bat with standard output not a terminal, the way scripts and the differential
tests run it (ADR-0044): no pager, decorations and colour off by default. The interactive pager
(`--paging=always`, `--pager`), `--set-terminal-title` and the terminal colour-scheme detection
behind `--theme=auto` are later work. syntect's highlighting engine (bat's dependency, MIT) is
rebuilt by hand in `Snip.Bat.Syntax`, and the TextMate theme reader in `Snip.Bat.Themes`.

## Measurements

Measured on 2026-12-17 with the pinned bat 0.27.0 release (`bat.exe`, Windows x64, from the cache
`Get-UpstreamBinaries.ps1` fills), output to a file or a pipe, from Git Bash, no config file and no
`BAT_*` variable set. `bat --version` prints `bat 0.27.0 (a1a7917)`, exit 0. `bat --list-languages`
prints 188 lines (`Name:ext,ext,...`); `bat --list-themes` prints 27 theme names when piped.

Fixtures: `a.txt` is `a\nb\n`; `s.txt` is `a\n\n\n\nb\tc\n`; `b.bin` is `x\0y`.

### Plain output (not a terminal)

| Command line | Output | Exit |
|---|---|---|
| `bat a.txt`, `--color=never a.txt`, `-p a.txt`, `-pp a.txt`, `-P a.txt`, `-u a.txt`, `-E a.txt`, `--pager=builtin a.txt` | `a\nb\n` (the bytes as they are) | 0 |
| `-n --color=never a.txt` | `   1 a\n   2 b\n` (with `-n` the number column is shown even when piped) | 0 |
| `bat b.bin` | `x\0y` (binary content written as it is when undecorated) | 0 |
| `printf q \| bat`, `printf q \| bat - a.txt` | `q`, `qa\nb\n` | 0 |
| `-s s.txt` | `a\n\nb\tc\n` (blank runs squeezed to one) | 0 |
| `-A s.txt` | `a␊\n␊\n␊\n␊\nb├──┤c␊\n` (tab drawn to the tab width, line feeds as `␊`) | 0 |
| `-r 1:1 -r 5 s.txt` | `a\nb\tc\n` (several ranges allowed; tabs not expanded without decorations) | 0 |
| `-r 2: a.txt` | `b\n` | 0 |
| `-H 1 a.txt` | `a\nb\n` (highlighting is colour only) | 0 |

### Decorations (`--decorations=always`, `--color=never`)

The default style draws a grid of `─` with `┬`/`┼`/`┴` at the column, a header
`     │ File: a.txt`, and numbered lines `   1 │ a`. The rule runs to the terminal width; with no
terminal it came out 79 columns wide here, so tests pass `--terminal-width`. Tabs expand to 4
columns (`--tabs`) once decorations are on.

| Command line | Output | Exit |
|---|---|---|
| `--style=numbers,header a.txt` | `     File: a.txt\n   1 a\n   2 b\n` | 0 |
| `--style=plain a.txt` | `a\nb\n` | 0 |
| `--style=header a.txt a.txt` | `File: a.txt\na\nb\n\nFile: a.txt\na\nb\n` (a blank line between files) | 0 |
| `--style=header b.bin` | `File: b.bin   <BINARY>\n` and no content | 0 |
| `--style=plain --tabs=2 s.txt` | `b c` on the last line (tab expanded to 2) | 0 |
| `-n -r 1:1 -r 5 s.txt` | `   1 a\n   5 b   c\n` | 0 |
| `--style=snip,numbers -r 1 -r 5 s.txt` | `   1 a`, then ` ...─ ─ … 8< ─ … ─` between ranges, then `   5 b   c` | 0 |
| `BAT_STYLE=numbers a.txt` | `   1 a\n   2 b\n` | 0 |

### Colour (`-f` or `--color=always`)

`-f a.txt` colours the grid `\e[38;2;131;148;150m` and text in 24-bit colour while
`COLORTERM=truecolor`; with `COLORTERM` empty the same text comes out in 8-bit colour
(`\e[38;5;231m`). `-f -l rust --style=plain a.txt` writes `\e[38;2;248;248;242ma\e[0m` per line
(default theme Monokai Extended on a dark terminal). `NO_COLOR=1` did not stop `-f`.

### Options

From `bat --help` (263 lines). Short forms in brackets.

| Area | Options | Part library |
|---|---|---|
| Content | `--show-all` (`-A`), `--nonprintable-notation <caret\|unicode>`, `--binary <no-printing\|as-text>`, `--tabs <T>`, `--squeeze-blank` (`-s`), `--squeeze-limit <N>`, `--strip-ansi <auto\|always\|never>`, `--sanitize <when>` | Paging |
| Lines | `--line-range <N:M>` (`-r`, repeatable), `--highlight-line <N:M>` (`-H`), `--diff` (`-d`), `--diff-context <N>` | Paging; `-d` with Decorations' Git changes |
| Syntax | `--language <language>` (`-l`), `--fallback-syntax <syntax>`, `--map-syntax <glob:syntax>` (`-m`), `--ignored-suffix <suffix>`, `--list-languages` (`-L`), `--file-name <name>` | Syntax |
| Style | `--style <components>` (default, auto, full, plain, changes, header, header-filename, header-filesize, grid, rule, numbers, snip), `--number` (`-n`), `--number-nonblank` (`-b`), `--decorations <auto\|never\|always>`, `--wrap <auto\|never\|character\|word>`, `--chop-long-lines` (`-S`), `--terminal-width <width>`, `--plain` (`-p`, repeatable: `-pp` also disables paging) | Decorations |
| Colour | `--color <auto\|never\|always>`, `--force-colorization` (`-f`), `--italic-text <always\|never>`, `--theme <theme>`, `--theme-light`, `--theme-dark`, `--list-themes` | Themes |
| Paging | `--paging <auto\|never\|always>`, `-P` (`--paging=never`), `--pager <command>`, `--unbuffered` (`-u`, ignored), `--quiet-empty` (`-E`), `--set-terminal-title` | Paging (pager later) |
| Info | `--completion <bash\|fish\|zsh\|ps1>`, `--diagnostic`, `--acknowledgements`, `--help` (`-h` short help), `--version` (`-V`) | hub |
| Config (hidden from `--help`) | `--config-file`, `--config-dir`, `--cache-dir` (print a path, exit 0), `--generate-config-file`, `--no-config`, `--no-custom-assets` | Options, hub |

`bat cache` is a subcommand (`-b`/`--build`, `-c`/`--clear`, `--source <dir>`, `--target <dir>`, `--blank`, `--acknowledgements`): it builds
or clears custom assets in the cache directory. `--lessopen` and `--no-lessopen` are not in this
build (exit 2, unexpected argument). Running `--generate-config-file` or `cache --build` writes
into the user profile; the measurements above removed what they wrote.

### Errors and exit codes

| Case | stderr | Exit |
|---|---|---|
| Success, including an unknown `--theme` | none; with colour on, `[bat warning]: Unknown theme 'nosuch', using default.` | 0 |
| Missing file (`missing.txt`, or among other files) | `\e[31m[bat error]\e[0m: 'missing.txt': The system cannot find the file specified. (os error 2)`; the other files are still printed, in order | 1 |
| A directory (`bat dd`) | `[bat error]: 'dd': Access is denied. (os error 5)` on Windows; the OS text differs on Linux and macOS | 1 |
| Unknown language (`-l nosuchlang`) | `[bat error]: unknown syntax: 'nosuchlang'` | 1 |
| Bad line range (`-r x`) | `[bat error]: invalid digit found in string` | 1 |
| Unknown option (`--bogus`) | clap: `error: unexpected argument '--bogus' found`, a `tip:` line, `Usage: bat.exe [OPTIONS] [FILE]...` / `bat.exe <COMMAND>` (the program name is the executable's) | 2 |
| Bad value (`--wrap bad`, `--style bad`) | `error: invalid value 'bad' for '--wrap <mode>'` and `[possible values: auto, never, character, word]`; `... for '--style <components>': Unknown style 'bad'` | 2 |

`[bat error]` is red (`\e[31m`) even with stderr redirected.

### Environment and configuration

`bat --diagnostic` lists the variables bat reads: `BAT_CACHE_PATH`, `BAT_CONFIG_DIR`,
`BAT_CONFIG_PATH`, `BAT_OPTS`, `BAT_PAGER`, `BAT_PAGING`, `BAT_STYLE`, `BAT_TABS`, `BAT_THEME`,
`BAT_WIDTH`, `BAT_THEME_DARK`, `BAT_THEME_LIGHT`, `COLORTERM`, `LANG`, `LC_ALL`, `LESS`,
`MANPAGER`, `NO_COLOR`, `PAGER`, `SHELL`, `TERM`, `XDG_CACHE_HOME`, `XDG_CONFIG_HOME`.
The config file is `%APPDATA%\bat\config` on Windows (measured with `--config-file`); its lines
are command-line options. The cache directory is `%LOCALAPPDATA%\bat`. Command-line options win
over `BAT_*` variables, which win over the config file (`--help` on `--style`).
