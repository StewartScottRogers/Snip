# ADR-0192 — snip ends a command when the reader of its output has gone

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-492)

## Context

`Snip.Console` dropped what a command wrote after the program reading its output had gone, as in `| head -1`. Every command
ran to its end and exited as if all of it had been read. Measured with the pinned upstreams, whose reader took ten bytes:

| Upstream | Windows | Linux |
|---|---|---|
| rg, one thread | 1 | 1 |
| rg, several threads, or `--files` | 0 | 0 |
| fd | 1 | 1 |
| fd `-x`, several threads (every command still runs) | 0 | 0 |
| fd `-x -j1` | 1, because the command itself fails | 1 |
| bat | 0, even with a file that is missing | 0 |
| jq | 2, `jq: error: writing output failed: Invalid argument` | 141 |
| mlr | 1, `mlr: write /dev/stdout: The pipe is being closed.` | 141 |
| gdu `-o-` | 1, `Error: scanning dir: write /dev/stdout: The pipe has been ended.` | 141 |
| gdu `-n`, eza, fzf `-f` | 0, even with a file eza cannot find | 141 |
| csvkit, duff | not measured | 141 |

141 is what a shell reports for a program the signal SIGPIPE ended.

## Decision

- **`Snip.Console` opens standard output with `OpenOutputReportingGoneReader` (ADR-0191)**, so the command's write throws
  `OutputReaderGoneException` and the command stops there.
- **A command that does nothing about it ends quietly with exit code 0**, in `Program.RunWhileOutputIsRead`. That is right for bat
  everywhere, and for gdu `-n`, eza and fzf `-f` on Windows.
- **A command whose upstream ends otherwise catches the exception itself**, because only the port knows its upstream. `snip find`
  exits 1, but goes on running the commands of `-x` and `-X`, dropping their output, as fd does. `snip json` and `snip data` write their upstream's message and exit 2 and 1 on Windows, and exit 141 elsewhere.
  The help of `snip data` exits 0 without a message on Windows, as mlr's does, and 141 elsewhere (BL-425).
- **`snip search` counts a file as a match before it prints it on several threads, and after it on one**, as rg does. That is why
  `x dir` exits 0 and `-j1 x dir` exits 1. On several threads it still looks at the other paths of the command line, so a missing
  one is reported and gives exit 2, as in rg.

## Consequences

- `snip find -x` with `-j1`, and `-X`, exit 0 where fd gives 1: snip reads the command's output itself, so the command does not
  see that the reader has gone (BL-560).
- `snip json` stops at the failed write, where jq on Windows runs its program to the end and then reports the failure. Errors
  of later inputs are therefore not printed.
- mlr words its message on Windows in more than one way, and `--csv` adds a line. `snip data` always gives the one above.
- `snip disk`, `snip list`, `snip fuzzy`, `snip csv` and `snip duplicates` exit 0 on Linux and macOS where their upstreams give 141, and `snip disk -o-`
  exits 0 on Windows where gdu gives 1 (BL-558, BL-559).

## Amendment, 2026-12-23: on one thread the size of the output decides (BL-481)

The 1 measured for rg on one thread holds for output of more than 8 KiB, or with `--line-buffered`. Smaller output is written once, at the
end, and rg ignores that this fails, so it exits as if all was read. `snip search` now does the same (ADR-0317).
