# ADR-0197 — snip view starts bat's pager behind a seam, and refuses the builtin one at a terminal

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-293)

## Context

ADR-0134 left `--paging=always` out of `snip view`. bat 0.27.0 chooses the pager in `src/pager.rs` and starts it in
`src/output.rs` (MIT, Bat.md). What it starts was measured with stand-in programs on the `PATH` that recorded their arguments
(Bat.md, "The pager"). bat also pages `--help` and `-h` when piped.

## Decision

- **The command line is built apart from the process.** `Snip.Bat.Pager` chooses the pager (`BatPager`), finds its program
  (`PagerProgramSearch`) and builds its arguments (`PagerCommandLine`) without touching the process. `IPagerProcesses` asks a
  pager for its version and starts it. Unit tests give a fake; `BatPagerDifferentialTests` starts real ones beside bat.
- **The program is looked for on the `PATH` only**, on every platform. .NET would look in the working directory first, so a
  program called `less` in a folder someone else made could run.
- **A pager writes to the process's own standard output only when the command does** (its writer is `Console.Out`), so that
  less can take over the terminal. In every other case (a pipe or file, the .NET API, the MCP server) its output is copied to the
  command's writer: a pager writing to the MCP server's standard output would break the protocol. Its standard error is
  treated the same way, and copied once the pager has ended.
- **snip counts as bat.** bat refuses itself as a pager, by the name it runs under, because it would start itself for ever.
  `snip view` refuses both `bat` and `snip`, and uses less in place of either when it comes from `PAGER`.
- **A pager that quits early ends the run with 0**, as bat's broken pipe does. How much was reported before that depends on the
  pipe's buffer, in bat as in snip.
- **`--pager=builtin` at a terminal is not yet ported (exit 2).** It is a pager of its own (the minus library). Without a
  terminal bat's shows nothing, reports nothing and stops at the first input that fails (measured); `snip view` does the same.

## Consequences

`snip view --help` starts less where there is one and warns where there is none, as bat does; `--paging=never` or `-P` stops
both. A program that runs `snip view` through the MCP server can name any program as the pager, as it already can with
`snip find -x` (ADR-0183). Not measured: Linux and macOS, where the choice follows bat's source and CI's differential tests.
