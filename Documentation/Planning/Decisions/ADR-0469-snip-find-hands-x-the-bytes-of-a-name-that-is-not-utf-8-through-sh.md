# ADR-0469: snip find hands -x and -X the bytes of a name that is not UTF-8 through sh

- Status: Accepted
- Date: 2026-12-26
- Decided by Claude under Stewart's delegation (BL-968)

## Context

`Process.Start` takes text and writes it as UTF-8, so a byte that is not UTF-8 reached the program as U+FFFD, the name of another file.
Measured on Linux (BL-964), `snip find -t f . e/bad<FF> -x rm` emptied the folder `e/bad<U+FFFD>`. fd hands the program the name's own bytes.

## Decision

On Linux and macOS a command line that holds such a byte, in the program or in an argument, is started as `/bin/sh -c <script>`. Each such
argument is spelled in ASCII with octal escapes; the script turns it back with `printf %b` and `exec`s the program, which so takes the
shell's place and keeps its process, streams and working directory. Every other command line is started as before. The program is looked
for by its bytes too, and a relative one from the working folder's bytes.

Rejected:

- **Not running the command and warning**, as `snip duplicates` leaves such files out (ADR-0447): fd runs it, and here the right bytes can be given.
- **`posix_spawn` by P/Invoke**: pipes, signal dispositions, waiting and killing would all be rebuilt beside .NET's own, for names that are rare.

## Consequences

- The program of such a command line has its environment as `sh` passes it on: `sh` may drop a variable whose name is no shell name.
- When `sh` cannot start a program that was found, the message is the shell's, not fd's.
- A batch of very many results, one of them not UTF-8, takes the shell longer to rebuild than to run.
- A change of `Snip.Walk` was not needed: BL-744 already lists, sizes and types such names by their bytes.
