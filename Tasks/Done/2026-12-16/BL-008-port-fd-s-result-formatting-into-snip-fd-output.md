---
id: BL-008
title: Port fd's result formatting into Snip.Fd.Output
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-001]
touches: [Snip.Fd.Output.UnitLibrary, Snip.Fd.Output.UnitTests]
requirement: none
created: 2026-12-16
completed: 2026-12-16
---
# BL-008 — Port fd's result formatting into Snip.Fd.Output

## Goal

Snip.Fd.Output prints results byte for byte as fd does: paths, `-0`, `-a`, `--format`.

## Context

Behaviour: Documentation/Product/Upstreams/Fd.md (BL-001).

## Acceptance criteria

- [x] Relative and absolute paths, null separators and `--format` placeholders match fd 10.5.2 on named cases.
- [x] Measure-CodeQuality.ps1 passes.

## Notes

- Measured fd 10.5.2 (`fd.exe`, Windows x64, MSYSTEM unset) on 2026-12-16 on a fixture of
  src/main.rs, src/sub/lib.rs, src/noext, docs/readme.md, data.json, .env and "my dir/a.tar.gz":
  default, `-0`, `-a` (with `src/`, `./src`, `src/../src`), `--path-separator` (X, empty),
  `--strip-cwd-prefix`, and 24 `--format` templates including brace edge cases. Each measured
  answer is pinned in `FdResultFormatterTests`, `FdFormatTemplateTests` and `FdAbsolutePathTests`.
- Added `FdResultFormatter` + `FdOutputSettings`, `FdFormatTemplate` (+ `FdFormatFragment`,
  `FdFormatToken`), `FdPathText` (the Rust `std::path` parts fd uses) and `FdAbsolutePath` (`-a`).
- Decisions (ADR-0017): the native separator is an input, not `Path.DirectorySeparatorChar`, so
  the tests pin Windows and Unix answers on every platform; stripping `./` (fd's auto rule: strip
  only with no search path and no `-0`/`-x`) and choosing the printed separator (`--path-separator`,
  or `/` when `MSYSTEM` is set on Windows) are the caller's (FdCommand's) decisions, passed in
  `FdOutputSettings`; `-a` is resolved lexically where fd canonicalises (differs only through a
  symbolic link in the search path).
- Not here: `--path-separator` validation (`A path separator must be exactly one byte`, exit 1) is
  option parsing, for Snip.Fd.Options; colour is filed as BL-042.
- No differential case: `snip find` is not wired yet (the wiring and differential tasks in Backlog).
  The tests pass the separator explicitly, so they are platform-neutral for CI on Linux and macOS.
- Quality: Measure-CodeQuality.ps1 -Library Snip.Fd.Output.UnitLibrary: 100% line, 100% branch,
  0 failing, worst CRAP 10. Build clean; fast tests green (Snip.Fd.Output.UnitTests 84 passed).

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: f1b8e3a6 c73dfc7b.
- 2026-12-16: Doing -> Done. Snip.Fd.Output prints fd 10.5.2's relative and absolute paths, -0 and --format output byte for byte
