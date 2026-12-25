# ADR-0425 — snip fuzzy -f --no-sort prints the matches each read completes, and stops its command when nobody reads them

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-754)

## Context

With `--no-sort` and neither `--tac` nor `--sync`, fzf 0.76.0 matches each line as it is read (`streamingFilter` in `src/core.go`, MIT) and
writes each match by itself. snip read everything first (ADR-0049), so an input that never ends printed nothing and filled the memory.
The measurements are in `Documentation/Product/Upstreams/Fzf.md`, "When `-f` prints".

## Decision

- **One write for each read.** A read gives what has arrived, at most 64 KiB as in fzf. The matches among the lines it completes are written
  together and flushed before the next read. No match waits for input that has not come, and a large file does not cost a write for
  each line.
- **Every source is read as it arrives:** standard input, the output of a command and the directory walk.
- **The command or walk is stopped when the filter fails**, above all when the program reading the output has gone. fzf on Linux is ended by
  SIGPIPE and leaves its command to find out for itself, and on Windows fzf goes on for as long as its input does. snip ends on
  both, because a run nobody reads has no use.
- **`SystemProcessRunner` closes the pipe to a reader that has returned** and drops what comes after. Before, a command that kept printing
  filled that pipe and the run waited for ever, even when cancelled. The interactive finder reads `reload` through the same code.

## Consequences

- A file of 1,000,000 lines (47 MB) on Linux: 13 to 17 seconds and 855 MB before, 6 to 8 seconds and 68 MB now, when every line matches, on a
  busy computer; fzf took 4 to 6 seconds and 10 MB. `yes` as input kept snip at 67 to 70 MB for 25 seconds.
- A run that is cancelled or fails has printed the matches up to there.
- The exit code after the reader has gone stays 0 on every platform (ADR-0192).
