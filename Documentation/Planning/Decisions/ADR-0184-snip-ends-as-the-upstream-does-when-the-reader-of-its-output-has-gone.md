# ADR-0184 — snip ends as the upstream does when the reader of its output has gone

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-492)

## Context

In `snip search x big.txt | head -1`, `head` ends after a line and leaves a pipe nobody reads. .NET's console stream says nothing
about that, on any platform, so every command ran on to its end and exited 0. Measured on the pinned upstreams with output larger
than the pipe and a reader that takes one byte, on Windows and in WSL:

| Command | Windows | Linux |
|---|---|---|
| rg, one thread (one file, `-j1`, `--sort`), `--json` | 1 | 1 |
| rg, several threads; `-c`, `--files` | 0 | 0 |
| fd | 1 | 1 |
| bat | 0 | 0 |
| jq | 2, `jq: error: writing output failed: Invalid argument` | SIGPIPE (141) |
| mlr | 1, `mlr: write /dev/stdout: The pipe is being closed.` | SIGPIPE (141) |
| eza, gdu, `fzf -f` | 0 | SIGPIPE (141) |
| gdu `-o -` | 1, `Error: scanning dir: write /dev/stdout: The pipe has been ended.` | SIGPIPE (141) |

## Decision

- **Standard output says so.** `ProcessStandardStreams.OpenOutput` fails a write to such a pipe with `OutputPipeClosedException`, an
  `IOException`. On Windows only a pipe is written to through the new `WindowsOutputPipe`; a file or the console keeps .NET's stream.
  Standard error still drops what nobody reads, so a command never fails for a message.
- **`Snip.Console` ends the command.** The exception unwinds the command, and `ClosedOutputPipe` turns it into the exit code and
  message of the table. A port needs no code for it, and the .NET API and the MCP server, which have no such pipe, are unaffected.
  Only `snip search` answers by itself, because its exit code depends on what it had found and on its threads.
- **141 is an exit code,** not a death by signal: .NET ignores SIGPIPE, and a shell shows 141 for both.
- **`duplicates` and `csv`** have no pinned binary to measure. Off Windows they end with 141: duff is a C program that leaves SIGPIPE
  alone, and csvkit restores the signal's default. On Windows they keep exit 0 (BL-504).
- **`disk -o -` on Windows** still ends with 0 and no message (BL-506).

## Consequences

A command stops soon after its reader has gone, instead of producing all its output. A port that catches `IOException` around its own
writing takes the closed pipe for a failure of its own: let `OutputPipeClosedException` pass. Other failures to write standard output,
such as a full disk, still end with an unhandled exception (BL-505).
