---
id: BL-007
title: Port fd's entry filters into Snip.Fd.Filters
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-001]
touches: [Snip.Fd.Filters.UnitLibrary, Snip.Fd.Filters.UnitTests, Documentation/Planning/Decisions/ADR-0016-fd-filters-over-a-filter-entry.md]
requirement: none
created: 2026-12-16
completed: 2026-12-16
---
# BL-007 — Port fd's entry filters into Snip.Fd.Filters

## Goal

Snip.Fd.Filters decides whether a walked entry matches fd's pattern, extension, type, size and time filters.

## Context

Behaviour: Documentation/Product/Upstreams/Fd.md (BL-001). Regex over System.Text.RegularExpressions; smart case as fd.

## Acceptance criteria

- [x] Regex and `-g` glob patterns, smart case, `-e`, `-t f/d/l/x/e`, `-S`, `--changed-within/before` each have unit tests.
- [x] Measure-CodeQuality.ps1 passes.

## Notes

- Measured fd 10.5.2 (Windows x64, local zone UTC-7) on two temporary fixtures, 2026-12-16:
  - Pattern: regex on the file name, smart case (`main` and `Main` find `Main.RS`; `-s main` does not).
    `-g` matches the whole name with smart case (`*.rs` finds `Main.RS`, `*.RS` does not find `main.rs`);
    `-g [` exits 1 with `[fd error]: error parsing glob '[': unclosed character class; missing ']'`.
  - `-e`: case-insensitive, a leading dot dropped, `tar.gz` works, needs a character before the dot
    (`-H -e rs` leaves out `.rs`), and matches directories (`dir.rs/`).
  - `-t`: `e` alone gives empty files and empty directories, `e`+`f` only empty files, `x` only
    executable files. On Windows fd counts `README` and `ABC` (no extension) executable but not `a.d`;
    deciding that is the command's job (ADR-0016).
  - `-S`: `+` at least, `-` at most, none exactly; units `b`, `k`/`kb`, `ki`/`kib`... case-insensitive;
    only files pass. `1x`, `+1.5k`, `2000` exit 2 with clap's `'<v>' is not a valid size constraint`.
  - Times: durations `2d`, `1 day`, `2days`, `1 d`, `1w 2d`, `1h30min`, `1y` work; `3M`, `1D`, `10`
    fail. Dates `YYYY-MM-DD` (midnight local), `... HH:MM`, `HH:MM:SS(.f)`, `T` separator, `Z` or an
    offset, `@unix`; `2020-6-16` and `... 1:00:00` fail. A failure exits 1 with
    `[fd error]: '<v>' is not a valid date or duration. See 'fd --help'.` Comparisons are strict.
- Decisions in ADR-0016 (Decided by Claude under Stewart's delegation): filters judge a `FilterEntry`
  record, regexes use `RegexOptions.NonBacktracking`, plain static `Regex` fields instead of
  `[GeneratedRegex]` (its generated code failed the coverage gate on the first measurement).
- Sensible defaults taken: `-F` (fixed strings) added beside regex and glob since it is one line;
  glob backslash escapes stay on (globset turns them off on Windows, where names hold no backslash);
  the error *texts* (clap, `[fd error]`) belong to the options/command tasks (BL-006, BL-010), so
  the library reports invalid values by `TryParse` returning false or a `FormatException`.
- The owner filter (`-o`), named in the library's CLAUDE.md but not in this task's criteria, is
  filed as BL-042.
- Measure-CodeQuality.ps1 -Library Snip.Fd.Filters.UnitLibrary: 0 failing members. Build clean, fast
  tests green (163 in Snip.Fd.Filters.UnitTests). Tests use a fixed `TimeProvider` and custom time
  zone and touch no disk, so they are platform-neutral for CI on Linux and macOS.
- `touches` widened to the new ADR file (always allowed).
## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: e971443a c73dfc7b.
- 2026-12-16: Doing -> Done. Snip.Fd.Filters decides fd's pattern (regex, -g, -F, smart case), -e, -t, -S and --changed-within/before filters, measured against fd 10.5.2
