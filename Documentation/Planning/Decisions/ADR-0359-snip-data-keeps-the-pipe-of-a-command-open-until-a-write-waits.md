# ADR-0359 — snip data keeps the pipe of a command open until a write waits

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-789)

## Context

`print`, `printn`, `dump`, `tee` and `emit` with `| command`, and `tee -p`, write to a command that may end or close its input early.
snip then crashed (`print | "echo x"`), or failed where mlr did not (`tee -p` with a command that does not exist). Measured with
mlr 6.24.0, 20 runs of each command line on Linux and on Windows:

- While the pipe has room for what the command did not read, mlr ends quietly with exit 0: up to 65,536 bytes on Linux and 4,096 on
  Windows. It did so in every run, whatever the command's exit code, and also when there was no such command.
- One byte more on Linux, and mlr hangs. After two minutes it ends with exit 1: `mlr: write |1: broken pipe` for text,
  `mlr: error on end-of-stream close: write |1: broken pipe` for records, `mlr: error closing tee "| c":` and the same for `tee -p`. On
  Windows the reason is `The pipe is being closed.` All 160 long runs on Linux and all 30 on Windows ended so.

`pkg/lib/halfpipe.go` (BSD-2-Clause) shows why: mlr never closes its own copy of the end the command reads from. Two minutes is how
often Go collects garbage when nothing else makes it, which closes the copy; that last step is inferred, not measured.

`system` and `exec` (`pkg/bifs/system.go`) give a command no input, drop what it writes to standard error, and give `(error)` when its exit
code is not 0. snip did none of the three, and left `SIGPIPE` ignored in what it started (ADR-0321).

## Decision

- **The same pipe.** `CommandInput` keeps snip's copy of the read end open too. A write that has waited for one second closes it, instead of
  the garbage collector. A command that is only slow goes on reading; for one that has gone the write fails with mlr's text and exit code. No
  write is timed before 4,096 bytes, which every pipe has room for, so a busy computer cannot turn a quiet end into an error.
- **No error is swallowed.** Nothing decides by an error code that a failure is harmless. A full disk stays an error, now in mlr's words
  (`write /dev/full: no space left on device`) and without the crash that 100,000 records gave.
- **One start for every command.** `| command` and `tee -p` start through `UnixCommandStart` and `WindowsCommandStart`, as `--prepipe` does.
  Off Windows `system` and `exec` do too. The default `SIGPIPE` is an attribute of the started program (`posix_spawnattr_setsigdefault`):
  the process snip runs in, such as a .NET API caller's, never has its own setting changed. `exec` with `dir` needs glibc 2.29; before that
  it starts through `Process`, where `SIGPIPE` stays ignored.
- **Nothing is left behind.** When a run ends in any way, `EndCommands` closes the input of every command and waits for it. If the run was
  cancelled, a command that is still there half a second later is stopped with everything it started.

## Consequences

- snip gives in about a second the error for which mlr takes two minutes. Past the pipe's size one test compares with mlr and takes
  those two minutes; the others use the measured text.
- Four differences from mlr are kept. snip waits for its commands, where mlr leaves them running. When an output fails at the end of the
  stream, the other files and commands still get everything, where mlr loses up to 4,096 bytes of each. When a program fails, its commands
  get what was printed before, which mlr may still hold and lose. On Windows a text a few bytes longer than the pipe may still end quietly.
- With `-I`, a failed write leaves the file as it was and no temporary file beside it.
