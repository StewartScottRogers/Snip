# ADR-0039 — ripgrep's --pre and -z run behind a child process seam in Snip.Ripgrep.Searcher

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-062)

## Context

`--pre`, `--pre-glob` and `-z/--search-zip` make ripgrep search a child process's output instead of a file. Unit tests
may not start real processes, and rg 16.0.0's behaviour differs by platform: it looks programs up on `PATH` only on
Windows (`resolve_binary` in `crates/cli/src/decompress.rs`, MIT).

## Decision

- `Snip.Ripgrep.Searcher.Preprocessing` holds the logic behind `IChildProcessStarter` / `IChildProcess`. The real
  starter, `SystemChildProcessStarter`, is excluded from coverage as ADR-0008 allows; only an Integration test may
  start a real process.
- `ExecutableResolver` mirrors `resolve_binary`. It takes the platform, `PATH` and a file test as parameters, so both
  platforms' answers can be tested on any OS. On Windows a `--pre` program that is not found is a startup error,
  `<prog>: could not find executable in PATH` (exit 2). A decompressor that is not found is dropped from the table, and
  its error becomes a `--debug` message, as measured.
- `PreprocessedInputOpener` follows `search.rs`. `--pre` wins over `-z`, and it gets the path as its argument and the
  file as its standard input. `--pre-glob` uses override semantics (the last matching glob decides, `!` excludes, and an
  unmatched file is excluded when any glob includes). `-z` picks a command by the last matching name glob, and otherwise
  by the file's magic number, as rg 16.0.0 does. A decompressor that cannot start leaves the file searched as it is.
- `ChildProcessInput` mirrors `CommandReader`. A failing exit found at the end of the output throws ripgrep's message,
  with standard error between two lines of 79 dashes or `<stderr is empty>`. When the search stops early, the failure
  counts only if standard error is not empty.
- Commands appear in messages in Rust's `{:?}` form: each word quoted, with backslashes and quotes escaped.

## Consequences

Wiring into `snip search` (printing `rg: <path>: ` and the `--debug` messages, and exit 2) belongs to BL-066. Real
process tests need a `Snip.Ripgrep.Searcher.IntegrationTests` project, which is filed as its own task.
