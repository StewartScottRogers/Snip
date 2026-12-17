---
id: BL-113
title: Port bat's command line, BAT_* variables and config file into Snip.Bat.Options
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.Options.UnitLibrary, Original/Bat/Snip.Bat.Options.UnitTests, Snip.slnx]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-113 — Port bat's command line, BAT_* variables and config file into Snip.Bat.Options

## Goal

Snip.Bat.Options parses bat 0.27.0's command line, BAT_OPTS and the BAT_* variables and its config file into one options record, with clap's exact error messages and exit code 2.

## Context

bat is MIT or Apache-2.0 (Documentation/Product/Upstreams/Bat.md, BL-024): its own Rust source at tag v0.27.0 may be read and translated, but its bundled syntaxes and themes only after each one's licence is recorded (ADR-0044). The pinned bat 0.27.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is bat with standard output not a terminal (ADR-0044, Original/Bat/Snip.Bat.UnitLibrary/CLAUDE.md). Create Snip.Bat.Options.UnitLibrary and its .UnitTests with the new-project skill (one line each in Snip.slnx), as Snip.Fzf.Options and Snip.Gdu.Options were. Translate src/bin/bat/clap_app.rs and config.rs. bat uses clap 4: --opt value, --opt=value, bundled short flags, -pp counted, -r and -m repeatable, possible-values lists, hidden --config-file, --config-dir, --cache-dir, --generate-config-file, --no-config, --no-custom-assets, and the cache subcommand's options. Option list, value sets and errors: Bat.md, Options and Errors tables. Precedence: command line over BAT_* variables over the config file (one option per line, # comments). Take environment variables and the file reader as injected seams. The error's Usage lines name the executable (bat.exe on Windows): take the program name as an input.

## Acceptance criteria

- [x] Every option in Bat.md's Options table, and the cache subcommand's, is recognised in its long and short forms with clap's value syntax and lands in a typed field.
- [x] Each command-line error in Bat.md's Errors table (exit 2: unexpected argument, invalid value for --wrap, Unknown style for --style) is pinned by a unit test with bat's exact stderr bytes.
- [x] BAT_OPTS, BAT_STYLE, BAT_TABS, BAT_THEME, BAT_THEME_LIGHT, BAT_THEME_DARK, BAT_PAGING, BAT_PAGER, BAT_WIDTH and the config file are read through injected seams with bat's precedence, pinned by unit tests.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Options.UnitLibrary passes every gate.

## Notes

- bat's source was not available offline, so the parser was built from `bat --help`, `bat cache --help` and the pinned bat.exe 0.27.0 (ADR-0002); every option, override, conflict, repeat rule and error text was measured (pairwise probes of all options for overrides and conflicts). Decisions in ADR-0052.
- Library: `Snip.Bat.Options.UnitLibrary` (`BatOptionsParser.Parse(programName, commandLine, readVariable, readTextFile, defaultConfigDirectory)` returns `BatOptions`, `BatCacheOptions` or clap's stderr bytes with exit 2; an unclosed quote in the config file or BAT_OPTS gives `[bat error]: Could not parse configuration file`, exit 1). 124 unit tests; Measure-CodeQuality: 100% line, 100% branch, worst CRAP 8.
- Measured and pinned: BAT_OPTS (when set, even empty) replaces the config file; BAT_* variables come after it and before the command line; BAT_WIDTH acts as `--terminal-width`; `--no-config` drops the config file and BAT_OPTS but keeps the variables; `bat cache` reads neither. `--sanitize` and the hidden `--no-pager` alias exist in this build although Bat.md's Options table had no `--no-pager`.
- Left out, filed as BL-128: bat drops some earlier arguments from the usage line of "unexpected value" errors (e.g. `BAT_OPTS=-n bat -A --show-all=x`). Deciding whether `cache` is a subcommand when a file named `cache` exists is the hub's (file system).
- `--ai-help` unchanged: `snip view` is not wired yet; the hub task that wires these options updates it.
- CI on Linux and macOS: the tests touch no file system, path separators (config paths built with Path.Combine on both sides) or OS text; fast tests green on Windows.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: a27bcd95 57e62134 8a92dc17 cc71697e.
- 2026-12-17: Doing -> Done. Snip.Bat.Options parses bat 0.27.0's command line, BAT_OPTS, BAT_* variables and config file with clap's exact errors
