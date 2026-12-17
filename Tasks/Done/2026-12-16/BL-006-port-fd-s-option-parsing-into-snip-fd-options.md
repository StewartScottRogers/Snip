---
id: BL-006
title: Port fd's option parsing into Snip.Fd.Options
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-001]
touches: [Snip.Fd.Options.UnitLibrary, Snip.Fd.Options.UnitTests]
requirement: none
created: 2026-12-16
completed: 2026-12-16
---
# BL-006 — Port fd's option parsing into Snip.Fd.Options

## Goal

Snip.Fd.Options turns an fd command line into a typed options record, with fd's errors and exit codes.

## Context

Option list and behaviour: Documentation/Product/Upstreams/Fd.md (BL-001). ADR-0002: fd's exact options.

## Acceptance criteria

- [x] Every option listed in Fd.md parses as fd 10.5.2 does, including combined short flags and `--` handling.
- [x] Invalid options give fd's message and exit code.
- [x] Measure-CodeQuality.ps1 passes.

## Notes

- Plan: a public `FdCommandLineParser.Parse(arguments, programName)` returns `FdParseResult` (an `FdOptions` record, or fd's stderr text and exit code). Internals: a slice catalogue (`FdOptionCatalogue`, one spec per option with what it sets), `FdCommandLineReader` (walks arguments as clap does: combined short flags, `-e=rs`/`-emd`/`--extension=rs`, `-` and the second `--` as positionals, `--` ending options, `-x` taking arguments up to `;`), `FdUsageErrors` (clap's texts), `SimilarOptionFinder` + `JaroSimilarity` (clap's suggestion), `UnsignedValueParser` (Rust `usize` messages).
- Every error text was measured on 2026-12-16 with the pinned fd 10.5.2 (`fd.exe`, Windows x64), including the usage line's order of used options and the trailing newline; the unit tests pin those bytes.
- Decisions (ADR-0016): fd options outside the slice give `snip find: option '<name>' is not yet ported from fd.`, exit 2; the caller passes the usage line's program name (`fd` or `fd.exe`); `--owner`/`-o` are known only to Unix builds, as in fd.
- Platform: the tests are pure string parsing with the Unix/Windows choice passed explicitly, so they do not depend on the platform (CI on Linux and macOS).
- Measure-CodeQuality.ps1 -Library Snip.Fd.Options.UnitLibrary: 100% line, 100% branch, 0 failing members, worst CRAP 10. Build clean; fast tests green (68 in Snip.Fd.Options.UnitTests).

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 79dfb85e 4d321bc3 c73dfc7b.
- 2026-12-16: Doing -> Done. Snip.Fd.Options parses fd 10.5.2's first-slice command line with fd's errors and exit codes
