---
id: BL-058
title: Port ripgrep's flag parsing and config file into Snip.Ripgrep.Options
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.Options.UnitLibrary/Flags, Original/Ripgrep/Snip.Ripgrep.Options.UnitTests/Flags]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-058 — Port ripgrep's flag parsing and config file into Snip.Ripgrep.Options

## Goal

Snip.Ripgrep.Options parses every ripgrep 16.0.0 flag listed in Documentation/Product/Upstreams/Ripgrep.md, with ripgrep's defaults, negations, validation, error texts and the RIPGREP_CONFIG_PATH config file.

## Context

ADR-0002. The flag list, the `--no-` negations, the `--x`-acts-as-`-x` quirk, the error texts and the environment variables are measured in Documentation/Product/Upstreams/Ripgrep.md. ripgrep's source may be read (MIT; Original/Ripgrep/Snip.Ripgrep.UnitLibrary/CLAUDE.md): crates/core/flags/defs.rs and parse.rs. Produce one immutable settings record the other parts read. File types are BL-059's, so keep -t, -T, --type-add and --type-clear as raw values here.

## Acceptance criteria

- [x] Every option in the Options table of Documentation/Product/Upstreams/Ripgrep.md, and every negation listed there, parses into the settings record, each covered by a unit test under Original/Ripgrep/Snip.Ripgrep.Options.UnitTests/Flags.
- [x] Each parse error in the error table of Documentation/Product/Upstreams/Ripgrep.md (unknown flag, missing value, invalid number, unrecognized choice, no pattern) produces that exact text and exit code 2 in a unit test.
- [x] A RIPGREP_CONFIG_PATH file's lines are read before the command line, a missing file reports `rg: failed to read the file specified in RIPGREP_CONFIG_PATH: ...` and the parse goes on, and --no-config ignores the file, each in a unit test that reads it through a file-system seam.
- [x] The library meets the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30 (Measure-CodeQuality.ps1).

## Notes

- Measured with the pinned rg 16.0.0 (rg.exe) on 2026-12-17: every error text in the doc's table, plus `--hidden=yes` (`invalid CLI arguments: unexpected argument for option '--hidden': "yes"`), `-x=3`, size errors (`invalid size: ...`, `size too big in`, `invalid integer found in size`), `-m +1` accepted, `--m x` reported as `-m`, `-uuuu` and `--unrestricted` x4 both reported as `-u`, `--path-separator` byte check, `--passthru -A0` turning passthru off, `-A1 -C3` = `-C3 -A1`, and RIPGREP_CONFIG_PATH lines trimmed with blank and `#` lines skipped and CRLF accepted. ripgrep's source was not available locally; behaviour comes from the binary and `rg --help`.
- Built in Original/Ripgrep/Snip.Ripgrep.Options.UnitLibrary/Flags: `RipgrepSettings` (one immutable record), `RipgrepCommandLineParser.Parse(arguments, configPath, IRipgrepConfigFileReader)` returning `RipgrepParseResult` (Settings, Messages, Error, ExitCode 2). Decisions in ADR-0035.
- Kept raw for the parts that validate them (ADR-0035): `-E` (`unknown encoding`), `--colors`, `--hyperlink-format`, the file type flags (ordered `TypeChanges`, BL-059) and separator escapes.
- The doc's negation list conflates flags and negations; the parser takes what rg 16.0.0 accepts (measured): e.g. `--ignore`, `--ignore-dot`, `--messages`, `--unicode`, `--pcre2-unicode`, `--require-git` are the negations of the `--no-*` flags.
- `IRipgrepConfigFileReader` has no real-file-system implementation here: the command wiring implements it with ripgrep's OS error text.
- Tests: 289 in Snip.Ripgrep.Options.UnitTests/Flags. Measure-CodeQuality.ps1: Snip.Ripgrep.Options.UnitLibrary 100% line, 100% branch, max complexity 10, 0 failing members. Tests are platform-neutral (no file system, paths or OS text; the fake reader's error text is a constant).

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 0fa04962 1ff555d6 3f0173c3 5970ef41.
- 2026-12-17: Doing -> Done. Snip.Ripgrep.Options parses every rg 16.0.0 flag, negation and RIPGREP_CONFIG_PATH into RipgrepSettings with rg's error texts
