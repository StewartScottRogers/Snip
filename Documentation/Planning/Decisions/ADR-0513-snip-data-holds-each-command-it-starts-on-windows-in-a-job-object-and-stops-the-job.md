# ADR-0513: snip data holds each command it starts on Windows in a job object, and stops the job

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-914)

## Context

With `MSYSTEM` set on Windows, `snip data` runs commands through MSYS2's `sh`, as mlr 6.24.0 does. `sh` starts a program through a process that
then goes, so `Process.Kill(entireProcessTree: true)`, which follows parent numbers, stopped `sh` and left what it ran (ADR-0381). Measured with
`sleep`, which ran on after a cancelled run and after a run that did not read all of a `--prepipe` command.

A Windows job object holds every program started under a member, whether its parent still runs or not.

## Decision

1. **On Windows every command `snip data` starts is put in a job object of its own.** Stopping the command stops the job, then walks the
   process tree as before, which also covers a command the system gave no job.
2. **`--prepipe`, `| command` and `tee -p` are put in the job before they run**, since `WindowsCommandStart` starts them suspended.
3. **`system` and `exec` are put in the job right after `Process.Start` returns.** `Process` cannot start a program suspended. A program that
   started another and lost it in that moment would leave it; `sh` takes far longer to load than that.
4. **The job does not stop its programs when it is closed.** It is stopped only where snip stops a command, so a command that ends by itself
   leaves running what it left running before.

## Consequences

- A cancelled run, and the end of a run that stops a `--prepipe` command, leave nothing of that command running, also under MSYS2's `sh`.
- A program that a stopped command started and meant to outlive it is stopped too.
