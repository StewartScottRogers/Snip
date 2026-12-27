# ADR-0481: snip data refuses a name or command that is not UTF-8 when it was read from a file

- Status: Accepted
- Date: 2026-12-26
- Decided by Claude under Stewart's delegation (BL-975)

## Context

ADR-0468 checks arguments and the working folder only. `snip data` also takes names from what it reads: a `--files` list, an `-s` argument
file, a `.mlrrc`, a program file and a record's value (`tee > $f`, `system`, `exec`). Since ADR-0420 it reads a byte that is not UTF-8 as a
lone surrogate, which .NET writes to the system as U+FFFD. Measured on Linux: with `bad` + `FF` beside `bad` + U+FFFD, `-I --files list`
rewrote the second file. mlr works by the bytes.

## Decision

Off Windows, `snip data` refuses such a text where it would leave snip, and never changes it:

- **Files** (`MillerDiskFiles`): opening, writing, rewriting, making a folder and asking about a name fail with
  `open x: the name is not UTF-8, and snip data would reach another file by it`, before the disk is asked anything.
- **Programs** (`NonUtf8CommandRefusingProcesses`): a command line, program name, argument, directory or variable that holds such a byte
  starts nothing. `system` and `exec` give `(error)`; a `| command`, `tee -p` or `--prepipex` input fails with a message.

A real U+FFFD is valid UTF-8 and passes. On Windows nothing changes.

Opening by bytes (`Shared/UnixPaths`, ADR-0423) was rejected for now: it only reads, and `-I`, `tee` and `split` also create and rename.

## Consequences

- mlr uses the named file or runs the command; snip fails or gives `(error)` instead. A `system` with such a byte in text that is no name
  is refused too.
- A folder given to `-f` is listed by .NET, so a program file in it whose name is not UTF-8 is still looked for under the U+FFFD name.
