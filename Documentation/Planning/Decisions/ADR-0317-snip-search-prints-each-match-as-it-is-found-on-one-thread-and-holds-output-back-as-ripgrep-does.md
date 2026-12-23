# ADR-0317: snip search prints each match as it is found on one thread, and holds output back as ripgrep does

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-481)

## Context

`snip search` built the output of each file whole (ADR-0176). A large file printed nothing until its search ended, its matches were
held in memory, and `tail -f log | snip search x` never printed. Measured on the pinned rg 16.0.0 (Windows x64):

- On one thread (`-j1`, `--sort`, one file or only standard input) rg writes through one 8 KiB buffer for the whole run. When
  standard output is not a terminal, a match therefore waits until the next one does not fit: `tail -f log | rg x | cat` shows
  nothing for a long time. With `--line-buffered`, and on a terminal, each line is written when it ends.
- On several threads each file is held in memory and written whole, whatever `--line-buffered` says.
- rg only notices that the reader of a pipe has gone when it writes, and it ignores a failure of the last write. With a reader that
  had gone before it started, `rg x file` exits 0 when the output fits in 8 KiB and 1 when it does not, and always 1 with
  `--line-buffered`. ADR-0192 had measured only large outputs, and `snip search` exited 1 for all of them.
- When a file cannot be read to its end, the lines printed before stay. No count, path, binary file message or `end` message of
  `--json` follows, and the file is in no total. `--files-without-match` reads on after a match, so it reports the error too.
- Before the binary file message rg prints the separator of the context group that the message replaces.
- rg looks at the first three bytes for a byte-order mark. When a line ends in them, it is searched before more is read.

## Decision

- On one thread `FilePrinter` prints a line when the searcher reports it, through `HeldOutputStream`, which holds back what rg does:
  8 KiB, or line by line. On several threads it prints into memory and `ResultWriter` writes the file whole.
- **While standard input is waited for, nothing is held back.** Before each read of standard input, what is held is written, also
  without `--line-buffered`. rg does not do this; the bytes are the same, and only sooner. `--block-buffered` turns it off. Files
  are never waited for, so for them output comes in rg's blocks and no write fails that rg would not have made.
- When such an early write fails, the search goes on until rg would have written, and only then ends. Snip thus reads as much of its
  input as rg does and exits with the same code. `--line-buffered` ends sooner, as in rg.
- A failed write is an `OutputGoneException`, which is no `IOException`, so it is not taken for a failure to read the file.
- A console or text reader is read as it gives its text (`Utf8ReaderStream`), not to its end first.

## Consequences

- On one thread memory is bounded by the longest line and the context asked for, also with `-c`, `-l` and `--json`. Under `-U` a file
  whose matches may cross lines is still read whole first (ADR-0301).
- On several threads the output of a file is held in memory until its search ends, as in rg. That includes standard input searched
  together with other paths.
- `tail -f log | snip search x | head -1` ends, as with rg, only when 8 KiB of matches have come; with `--line-buffered` it ends at the
  next match.
