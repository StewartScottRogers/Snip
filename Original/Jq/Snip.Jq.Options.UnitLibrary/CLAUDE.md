# Snip.Jq.Options.UnitLibrary

jq's command-line options: input modes, output formatting, --arg and friends. Part of the jq port behind `snip json`.

Follow the root CLAUDE.md and `Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md` (licence and attribution). Keep this project's own rules here, at most 8,192 characters.

## How it follows jq-1.8.2's `src/main.c`

- `JqCommandLineParser.Parse` is `main`'s option loop: `isoptish` (a dash then a dash or an ASCII letter), `--`, the program as the first operand, then input files, or positional values after `--args`/`--jsonargs`. Options may come anywhere; short ones bundle (`-abcSjMr`), and `-L` takes the rest of its bundle (`-Ldir`) or the next argument.
- `JqOptionTable` lists every option in the order of `main`'s `isoption` chain, one entry each; `JqOptionHandlers` holds the ones with parameters. Add an option as one table line.
- The loop ends where jq's does: a usage error (`die()`: the message, then `JqUsageText.UsageErrorFooter`, exit 2), `-h`, `-V`, `--build-configuration`, `--run-tests`, or an unreadable `--slurpfile`/`--rawfile` (`jq: Bad JSON in ...`, exit 2, no footer). `JqParseResult.CommandLine` holds what was read up to there.
- Named arguments: the first use of a name wins, and a later `--argjson`/`--slurpfile`/`--rawfile` for it is neither parsed nor read. `--argjson` and `--jsonargs` text must be exactly one JSON value (`jv_parse`), read with `Snip.Jq.Json`.
- `--slurpfile`/`--rawfile` files come through `IJqArgumentFileReader`; the wiring gives it the real disk, with the Windows build's text-mode translation applied there.
- Standard error is bytes: an unknown short option prints the first UTF-8 byte of the letter, as jq does.
- `JqUsageText.Help(includeBinaryOption)`: the Windows build lists `-b, --binary`, the Linux and macOS builds do not. `BuildConfiguration` is per release binary. Texts end in LF; the wiring applies Windows text mode.
- Not decided here: colour by default (terminal, `NO_COLOR`), the default program `.` when stdin or stdout is not a terminal, `-L` paths' `realpath`, loading `-f` files. The wiring does those.

## Known difference

The Windows jq build tests `isalpha` in the C runtime's locale, so `-é` is an option there (`jq: Unknown option -` and byte 0xC3). This port treats only ASCII letters as option letters, as the C locale does (the Linux and macOS builds were not measured for this).
