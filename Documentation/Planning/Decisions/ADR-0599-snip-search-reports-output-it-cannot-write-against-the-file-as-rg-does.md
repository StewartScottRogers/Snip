# ADR-0599 — snip search reports output it cannot write against the file, as rg does

- **Status:** Accepted
- **Date:** 2026-12-31
- **Decided by Claude under Stewart's delegation**

## Context

`snip search` took every failed write for a gone reader of a pipe, so on a full disk it ended with exit code 0 or 1 and no
message (ADR-0598 left this to a task). rg 16.0.0 was measured on Linux with standard output on `/dev/full`:

- A write that fails while a file is printed is `rg: <path>: No space left on device (os error 28)`; the search goes on and the
  exit code is 2. `--no-messages` hides the line and keeps the code.
- What rg still holds when the search ends, and the totals of `--stats`, are dropped without a word: a small search on one
  thread ends with exit code 0 and says nothing.
- `--files` with a list longer than its 8 KiB buffer says `rg: No space left on device (os error 28)` once, even under
  `--no-messages`, and exits 2. A shorter list is quiet.
- `--type-list` is quiet with exit code 0; `--help`, `--version` and `--generate` complain and exit 2 (ADR-0598).

## Decision

- `HeldOutputStream` turns `OutputWriteFailedException` into `OutputUnwritableException` and keeps what it held, as Rust's
  `BufWriter` does, so a later line that fits is taken. A gone reader is `OutputGoneException`, as before.
- A search reports it against the file being printed and goes on; a listing ends with it.
- `--files` holds its output in the same 8 KiB stream as a search, not in a `BufferedStream` of 4 KiB, so that the list at which
  it starts to complain is rg's.

## Consequences

- After the first failure on one thread, how much room is left depends on the sizes of the single writes, which differ from
  rg's, so which of the later files are named can differ; the exit code does not (`KnownDifferences.txt`).
- A writer of the caller's own, as the .NET API and the MCP server give, is treated as before.
