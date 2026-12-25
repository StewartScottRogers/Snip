# ADR-0025 — fd's --exec commands as real processes: output, missing programs and the batch command-line limit

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation

## Context

BL-046 puts real processes behind the `IFdCommandLauncher` seam of ADR-0022: `ProcessCommandLauncher`
starts each `-x`/`-X` command, and `BatchCommandLineLimit` splits an `-X` batch so no command line
passes the platform's limit, as fd 10.5.2 does. Measured against the pinned fd 10.5.2 on Windows:

- A missing program prints `[fd error]: Command not found: "<program>"` once per run and fd exits 1,
  for `-x` and `-X` alike.
- fd splits an `-X` batch by a cost per argument of its UTF-8 bytes plus 9, the program included,
  and keeps each command line's total at most 8191 on Windows. With `../j.exe -n
  '$ARGS.positional|length' --args` and paths `./1000.txt` onwards it runs 427 paths in the first
  batch (75 + 427 × 19 = 8188; one more is 8207). Program length, extra fixed arguments and path
  length all moved the split exactly as that rule predicts; the environment's size did not.

## Decision

- `ProcessCommandLauncher` starts the program with `ProcessStartInfo.ArgumentList` (no shell), its
  standard input inherited from snip, and its standard output and error redirected to the streams
  it is given, so every host (console, API, MCP) receives the bytes. A `Win32Exception` whose native
  error is 2 (no such file, reported by .NET on Windows, Linux and macOS alike) is
  `ProgramNotFound`; any other start failure is `LaunchFailed` with .NET's message for the error
  (since ADR-0380 the launcher finds the program itself, and the message is the system's own with `(os error N)`, as fd prints it).
- With `writeEachCommandWhole` (fd's parallel `-x`), each command's output is held until it ends
  and then written, standard output then standard error, under one lock, so jobs never interleave.
  Without it (`-X`, or one thread), output passes through as it arrives.
- Cancelling kills the command's whole process tree.
- `BatchCommandLineLimit` costs a command line as measured above and closes a batch when the next
  path would take any command past the limit or `--batch-size` is reached; a path that alone passes
  the limit still runs, alone. Windows uses fd's measured 8191. Linux and macOS use 131072: fd there
  derives its limit from the system's ARG_MAX, which no pinned binary on this Windows lane could
  measure; 131072 stays well under ARG_MAX on both (2 MiB on Linux by default, 1 MiB on macOS), so a
  run never fails, though a very large batch may be split more often than fd splits it.

## Consequences

- `snip find -x`/`-X` run real commands once BL-010 wires the launcher into `FdCommand`.
- A launch failure other than a missing program words its message as .NET does, not as Rust's
  `io::Error` does; only a differential case on such a failure would show it.
- The Unix split point is a known approximation; a lane on Linux or macOS can measure fd there and
  replace `UnixLimit`.
