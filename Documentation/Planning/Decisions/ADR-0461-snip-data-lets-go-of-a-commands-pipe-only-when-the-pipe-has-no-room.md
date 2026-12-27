# ADR-0461 — snip data lets go of a command's pipe only when the pipe has no room

- **Status:** Accepted
- **Date:** 2026-12-26
- **Decided by:** Claude under Stewart's delegation (BL-872)

## Context

ADR-0359 closes snip's copy of the end a command reads from once a write has taken one second. The timer measures time, not waiting. On a
busy computer a write that has all the room it needs can take longer, and when the command has gone, every write after that fails:
`mlr: write |1: broken pipe`, exit code 1, where mlr ends quietly. Shown on Linux by holding every write back 1.5 s with
`strace -e inject=write:delay_enter=1500000`: `printn` of 65,536 characters to `exit 0`, which snip writes in 64 pieces, failed. mlr
under the same delay ended with exit code 0.

## Decision

- When the second is up, `CommandInput` asks whether the write waits for room. If not, it is only late: the copy is kept and the question
  is asked again a second later. If it waits, the copy is closed, as before.
- On Linux `LinuxPipeWriteStream` answers. It sets the written end to not wait, so the system itself says when the pipe takes no more, and
  only then does the stream wait, with `poll`.
- On Windows and macOS the answer is always "it waits", so time alone decides there, as before. A pipe that is exactly full holds 4,096
  bytes on Windows, and no write is timed before that. On macOS `fcntl`, whose last argument is variable, cannot be called this simply.
- Not chosen: `poll` when the second is up reports a pipe not writable once all its buffers are in use, although a small write still fits
  in the last one (measured: the 63rd write of 64 failed). Counting the bytes against the pipe's size fails because Linux gives a user
  with many pipes smaller ones, and a write the count calls safe would then wait for ever.

## Consequences

- Linux gives a user who holds many pipes new ones of 8,192 bytes. Then the 65,536 characters do not fit, and both mlr (after two
  minutes) and snip end with the broken pipe (measured). Where the shortage starts or ends between the two runs, they disagree, as two
  runs of mlr would.
