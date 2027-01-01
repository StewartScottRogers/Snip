# ADR-0597: snip diff paginates through /usr/bin/pr, compares links as the pinned diff does, and refuses --speed-large-files

- Status: Accepted
- Date: 2026-12-31
- Decided by Claude under Stewart's delegation

## Context

BL-1035: `-l`, `--no-dereference` and `--speed-large-files` (`-H`) were refused. Each was measured from the pinned diff 3.12
(Linux, and the MSYS build on Windows); none of diffutils' source was read (ADR-0590).

## Decision

### `-l`, `--paginate`

- Each comparison that writes something goes through `/usr/bin/pr -h TITLE`, where TITLE is the command line a directory
  comparison would have headed it with. It is run by its full path with those two arguments and no shell, so no name or label
  can name another program or add an argument. `pr` is also run for files that differ, and for `-y` without
  `--suppress-common-lines`, when nothing is written. What diff says itself (`Files ... differ`, `Only in ...`) goes straight
  to standard output. `--color=auto` colours nothing.
- A `pr` that fails ends the whole run with exit code 2 and diff's words.
- `SideEffectGate` is asked before `pr` is started, so the MCP server, which refuses programs, starts none.
- The pinned Windows build comes with no `pr` and answers `subsidiary program '/usr/bin/pr' not found`. So does `snip diff` on
  Windows, and it starts nothing: `\usr\bin\pr` there would be whatever someone put on the current drive.

### `--no-dereference`

- A link is itself: two links are the same when they hold the same words, a link differs from anything else, and a link to a
  directory is not entered. A name that ends in a separator still follows.
- A link beside nothing is trouble with diff's words, also under `-N` and `-P`.
- On Windows a target is written as the pinned MSYS build writes it: `/` between names, a full path under `/cygdrive`.
- Standard input beside a link is refused: diff names the kind of thing standard input is, which is not looked for here.

### `--speed-large-files`, `-H`

Still refused. It changes output: of 80 pairs of files of up to 100,000 lines, diff 3.12 wrote other bytes with it for one
(5289 lines without it, 5291 with it). Which changes it chooses would have to be measured from the binary rule by rule, and
accepting it and doing nothing would write other bytes than diff.

## Consequences

- The differences kept are lines in `KnownDifferences.txt`.
- `-l` is the one thing `snip diff` starts a program for. It still writes no file.
