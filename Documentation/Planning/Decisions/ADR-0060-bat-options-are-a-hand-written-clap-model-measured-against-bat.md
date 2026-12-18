# ADR-0060: bat's options are a hand-written model of clap, measured against bat 0.27.0

- Status: Accepted
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-113)

## Context

bat parses its command line with clap 4 and adds the config file, `BAT_OPTS` and the `BAT_*`
variables in `src/bin/bat/config.rs`. Snip is base class library only, so there is no clap. bat's
source was not available offline in the run that built `Snip.Bat.Options`; the pinned `bat.exe`
decides the right answer anyway (ADR-0002).

## Decision

`Snip.Bat.Options.UnitLibrary` holds a small clap model (`BatCommandLineParser`) driven by an option
table (`BatArgumentTables`) taken from `bat --help` and `bat cache --help`. Every rule in it was
measured with the pinned binary:

- Long options take `--opt value` and `--opt=value`; short ones bundle (`-nl rust`, `-lrust`,
  `-l=rust`); `-p` counts; `-r`, `-H`, `-m`, `--file-name`, `--ignored-suffix` and `--style` keep every
  value; any other option repeated keeps the last value.
- `--list-themes`, `-L`, `--completion`, `--diagnostic`, `--acknowledgements`, `-h`, `-V` and the
  hidden config options cannot repeat; every cache option cannot repeat.
- Overrides: `-p` and `-n`/`-b` remove each other; `-P` (`--no-paging`, hidden alias `--no-pager`)
  and `--paging` remove each other. Conflicts: `-A`/`-l`, `-d`/`-r`, `-f`/`--color`,
  `-f`/`--decorations`, `--list-themes`/`-L`, `--config-file` with either list; `cache -b`/`-c`.
- Errors carry clap's text and usage line. The usage line lists the visible arguments given, in
  order, then `[FILE]...` or `<FILE>...`; an option whose value was given as the next argument and is
  still pending is left off for "unexpected value", and the arguments of a short bundle are left off
  when that bundle holds an unknown letter, as bat does. Suggestions use Jaro similarity above 0.7
  over visible long names and aliases.
- Sources: the config file (`BAT_CONFIG_PATH`, else `config` in `BAT_CONFIG_DIR` or the default
  directory), or `BAT_OPTS` in its place whenever `BAT_OPTS` is set, even empty; then `BAT_TABS`,
  `BAT_THEME`, `BAT_THEME_DARK`, `BAT_THEME_LIGHT`, `BAT_PAGER`, `BAT_PAGING`, `BAT_STYLE` and
  `BAT_WIDTH` as their options; then the command line, so later sources win. `--no-config` drops the
  config file and `BAT_OPTS` but keeps the variables; `bat cache` reads neither. Lines are split like
  the shell-words crate; an unclosed quote is `[bat error]: Could not parse configuration file`, exit 1.
- `cache` is the subcommand only as the first argument; elsewhere it is a file.
- bat parses its command line alone before it reads any of those sources (BL-135, measured): an
  error there wins over every error in the config file, `BAT_OPTS` or the variables, an unclosed
  quote included, and its usage line holds only command-line arguments
  (`BAT_OPTS=-n bat -A --show-all=x` prints `Usage: bat.exe --show-all [FILE]...`). Only a command
  line that parses alone is parsed again with the sources in front of it.

## Consequences

bat drops the cache subcommand when a file named `cache` is in the current directory; the hub,
which owns the file system, decides that.
