---
id: BL-082
title: Port gdu's command line and config file into Snip.Gdu.Options
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Gdu/Snip.Gdu.Options.UnitLibrary, Original/Gdu/Snip.Gdu.Options.UnitTests, Snip.slnx]
requirement: none
created: 2026-12-17
completed: 2026-12-18
---
# BL-082 — Port gdu's command line and config file into Snip.Gdu.Options

## Goal

Snip.Gdu.Options parses gdu 6.0.0's command line and its YAML config file into an options record, with gdu's exact error messages and exit code 1.

## Context

gdu is MIT (Documentation/Product/Upstreams/Gdu.md, BL-022), so its Go source at tag v6.0.0 may be read and translated; the pinned gdu 6.0.0 binary decides the right answer (ADR-0002): measure before pinning. BCL only. Scope is gdu's non-interactive mode (Original/Gdu/Snip.Gdu.UnitLibrary/CLAUDE.md). Create Snip.Gdu.Options.UnitLibrary and its .UnitTests with the new-project skill (one line in Snip.slnx). gdu uses cobra/pflag: --flag value, --flag=value, bundled short flags (-npa), list flags split on commas, bool flags accept =true/=false, positional directories anywhere. Errors are one stderr line, Error: <message>, exit 1 (Gdu.md, Errors table: unknown flag: --bogus; invalid argument "x" for "-t, --top" flag: strconv.ParseInt: parsing "x": invalid syntax; --interactive and --non-interactive cannot be used at once). The config file is --config-file, else .gdu.yaml in the home directory (USERPROFILE on Windows, HOME elsewhere), keys are the long option names (configuration.md at the tag); a missing file prints gdu: ignoring the config file: ... and carries on. Parse only the YAML gdu's keys need, by hand. Take the home directory and file reader as injected seams, never Environment directly in a unit. Translate cmd/gdu/main.go's flag definitions.

## Acceptance criteria

- [x] Every option in gdu 6.0.0's --help (Gdu.md, Options table) is recognised in its long and short forms with pflag's value syntax, and lands in a typed field.
- [x] Each error in Gdu.md's Errors table that comes from the command line or a time filter value (--max-age, --min-age, --since, --until) is pinned by a unit test with gdu's exact message.
- [x] The config file is read through injected seams before the command line, which overrides it; a missing --config-file gives gdu's ignoring message, pinned by a unit test.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Gdu.Options.UnitLibrary passes every gate.

## Notes

- 2026-12-17 (lane 1, first claim): handed back for its budget, nothing committed but this file; the code is left
  uncommitted for the shift to stash. What the stash holds:
  - `Snip.Gdu.Options.UnitLibrary` and `.UnitTests` created, both lines in `Snip.slnx`. Translated from gdu v6.0.0's
    `cmd/gdu/main.go` (flags), `cmd/gdu/config.go` (config load), `cmd/gdu/app/app.go` (YAML keys of `app.Flags`,
    which differ from flag names: `sequential-scanning`, `ignore-dir-patterns`, `ignore-from-file`, `use-si-prefix`,
    `profiling`, `web.listen`, `web.open-browser`), `cmd/gdu/app/settings.go` (`validate`) and
    `internal/timefilter/timefilter.go`.
  - Public: `GduCommandLine.Parse(args, IGduConfigFileSystem)` -> `GduCommandLineResult(Options, Error,
    ConfigMessages)`; `GduOptions` (every flag typed, plus config-only keys); `GduOptionsValidator.Validate(options,
    pathCount)` (min-size, the ten conflicts, output-attrs, read-from-storage, multi-path); `GduTimeFilter.Parse`.
    Internal: `GduSettings` table, `GduFlagParser` (pflag), `GoStrconv`, `GoCsv`, `GoQuote`, `GduYamlReader`,
    `GduYamlDecoder`, `GduConfigApplier`, `GduConfigLoader`.
  - Decided (sensible defaults): config messages are only collected, the caller prints them after the command line
    parsed, as gdu does in `runE` (measured: `--help` prints none). `help`/`completion` subcommands are left to
    BL-088. The `cleanup` config subtree is read without checking its keys. Unmeasured yaml.v3 syntax errors use
    approximate texts; the measured ones (unclosed `[`, `could not find expected ':'`, `mapping values are not
    allowed in this context`) match.
  - Measured with gdu 6.0.0 and pinned in tests: every Errors-table line from the command line and time filters,
    `flag needs an argument` (long and short), `unknown shorthand flag: 'z' in -z` for `-npz`, `bad flag syntax`,
    CSV errors with columns, `value out of range`, config `ignoring unknown settings: foo (line 2), bar (line 4)`,
    `cannot unmarshal !!str ... into int|bool`, `!!seq into string`, duplicate keys, YAML 1.1 `yes`/`on` bools.
  - State: build clean; 142 unit tests green. `Measure-CodeQuality.ps1 -Library Snip.Gdu.Options.UnitLibrary`
    FAILS: line 79%, branch 77%, 46 failing members.
- What is left for the next claim:
  1. Remove the three `[GeneratedRegex]`s (`GduYamlDecoder.FloatPattern`, `GduTimeFilter.DurationPart` and
     `Rfc3339`): their generated code counts against the gates (most of the uncovered lines and CRAP 5493). Write
     hand-built scanners instead.
  2. Split every method the script measures over complexity 10 (it counts `&&`, `||`, `?:`, `??` and switch arms):
     `GduYamlReader.KeyEnd/FlowItems/WithoutComment/ClosingQuote/ReadMapping/ReadNested`, `GduFlagParser.ParseLong/
     ParseShorthand`, `GoCsv.ReadQuoted`, `GduYamlScalar.IsNull`, `GoQuote.Escape/EscapeOther`, `GoStrconv.ParseInt/
     ParseUnsigned/DigitValue/UnderscoresBetweenDigits`, `GduYamlDecoder.DecodeScalar/Tag`, `GduConfigApplier.Apply/
     CheckField`, `GduTimeFilter.UnitNanoseconds` (use lookup tables for the switch-like ones).
  3. Cover the branches left: `KeyEnd` lines 176-177 (key starting `[`/`{`), `Tag` 92-93 (`!!null`),
     `ParseValue`'s String arm, `DefaultConfigFile`'s `error ?? ""`, `DigitValue`'s fallthrough.
  4. Write ADR-0040 (the hand-built YAML subset and its syntax error texts; config messages collected, printed by the
     caller) - the project's CLAUDE.md already cites it - with its README row.
  5. Measure again, tick the criteria, commit.

- 2026-12-18 (second claim, Claude sub-agent): resumed from the code left in lane-5's worktree (no stash held it).
  - The three generated regexes are gone: `GduRfc3339`, `GduYamlFloat` and a hand scan in `GduTimeFilter`. Every
    method over complexity 10 is split; `Measure-CodeQuality.ps1 -Library Snip.Gdu.Options.UnitLibrary`: line 100%,
    branch 100%, 0 failing members, worst CRAP 10; 259 unit tests green.
  - Measuring gdu 6.0.0 showed eight pinned YAML texts were wrong (never measured): yaml.v3 prints `line N:` from the
    context's or problem's 0-based mark, plus one for a scanner error, and none on the first line. The reader now
    raises `GduYamlSyntaxException` with those marks; flow collections have their own reader
    (`GduYamlFlowReader`); a plain value folds over deeper key-less lines; `a: b: c` is refused; lines after a
    flow root are ignored. The decoder now resolves `!!timestamp` (`GduYamlTimestamp`) and unsigned `!!int`, and
    decodes a float into an int as yaml.v3 does (`min-size: 1.5` is 1, not an error). Every new pin was measured.
  - ADR-0040 was another lane's number, so the decision is ADR-0123 (with its README row).

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 13388d18 745fbb3d ad261236 7aec4c8f.
- 2026-12-17: Doing -> Backlog. Code and 142 tests are written (uncommitted, for the stash); left: drop the generated regexes, split methods over complexity 10, cover the last branches, write ADR-0040, pass Measure-CodeQuality
- 2026-12-18: Backlog -> Doing. Criteria at claim: 13388d18 745fbb3d ad261236 7aec4c8f.
- 2026-12-18: Doing -> Backlog. Shift stopped at 07:14 on Stewart's say-so (no herdr tabs); requeued for Claude sub-agents. No work from the lane was integrated.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 13388d18 745fbb3d ad261236 7aec4c8f.
- 2026-12-18: Doing -> Done. Snip.Gdu.Options parses gdu 6.0.0's command line over its YAML config file with gdu's measured errors; 259 unit tests, 100% line and branch coverage
