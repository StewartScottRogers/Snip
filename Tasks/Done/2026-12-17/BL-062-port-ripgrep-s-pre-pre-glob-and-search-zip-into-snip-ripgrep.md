---
id: BL-062
title: Port ripgrep's --pre, --pre-glob and --search-zip into Snip.Ripgrep.Searcher
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-061]
touches: [Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary/Preprocessing, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitLibrary/Snip.Ripgrep.Searcher.UnitLibrary.csproj, Original/Ripgrep/Snip.Ripgrep.Searcher.UnitTests/Preprocessing]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-062 — Port ripgrep's --pre, --pre-glob and --search-zip into Snip.Ripgrep.Searcher

## Goal

Snip.Ripgrep.Searcher runs --pre commands (filtered by --pre-glob) and -z decompressors as child processes and searches their output, as rg 16.0.0 does.

## Context

--help in Documentation/Product/Upstreams/Ripgrep.md: -z supports gzip, bzip2, xz, LZ4, LZMA, Brotli and Zstd files through binaries on PATH, and a missing binary is reported only under --debug. Child processes go behind a process seam for unit tests; real ones only in an IntegrationTests project. ripgrep source: crates/cli/src/decompress.rs (MIT).

## Acceptance criteria

- [x] Unit tests through a process seam cover --pre, --pre-glob (including `!` exclusion) and -z choosing the decompressor by file extension.
- [x] A missing decompressor or --pre command gives rg 16.0.0's message and exit code, measured and pinned in a unit test.
- [x] The library meets the quality gates: 100% line and branch coverage, complexity at most 10, CRAP at most 30 (Measure-CodeQuality.ps1).

## Notes

- Added `Snip.Ripgrep.Searcher.UnitLibrary.csproj` to touches: `--pre-glob` needs `GitignoreGlob` and `-z` needs `Glob`, both from `Snip.Globset`, so the project now references it. No task in Doing on origin/work/dark-factory names that file.
- The design is in ADR-0039. `PreprocessedInputOpener` resolves `--pre` and the `-z` table, chooses per file and starts through `IChildProcessStarter`. `ChildProcessInput` turns a failing exit into rg's message. `ExecutableResolver` mirrors `resolve_binary`, which searches PATH only on Windows. The ripgrep 16.0.0 source was read (MIT, licence recorded in Ripgrep.md): `decompress.rs`, `process.rs`, `search.rs`, `hiargs.rs`.
- Measured with rg 16.0.0 on Windows:
  - `--pre nosuchprog` prints `rg: nosuchprog: could not find executable in PATH` and exits 2, even when `--pre-glob` excludes every file.
  - `-z` with gzip missing from PATH searches the raw file and exits 0. `gzip: could not find executable in PATH` appears only under `--debug`.
  - A `--pre` that exits 3 with `err` on stderr prints `rg: a.txt: preprocessor command failed: '"<prog>" "a.txt"': `, then `err` between lines of 79 dashes, and exits 2. Its stdout is still searched.
  - An invalid `--pre-glob '{a'` prints rg's glob error and exits 2.
  - Each message is pinned in `PreprocessedInputOpenerTests`.
- Taken as defaults:
  - The magic-number fallback (`build_by_magic`) is ported because rg 16.0.0 has it.
  - On Linux and macOS a missing `--pre` fails per file with `preprocessor command could not start: ...` (the source says so; this lane could not measure it there). The tests pass the platform as a parameter, so they run the same on every OS.
- Left to BL-066, which depends on this task: printing the `rg: <path>: ` prefix and the `--debug` messages, exit 2, and formatting `GlobSyntaxException`.
- Real-process tests are filed as BL-090.
- Quality: Measure-CodeQuality reports Snip.Ripgrep.Searcher.UnitLibrary at 100% line and 100% branch coverage, 0 failing members, worst CRAP 10. `dotnet build` is clean and all 31 fast test projects pass. Every test is platform-neutral (fully qualified paths come from `Path.GetTempPath()`, and fakes stand in for processes), so CI on Linux and macOS should stay green.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 9cc99501 11b705c5 5970ef41.
- 2026-12-17: Doing -> Done. Snip.Ripgrep.Searcher runs --pre (filtered by --pre-glob) and -z decompressors through a child process seam with rg 16.0.0's messages
