# ADR-0453: snip data gives a command its streams on Windows without making them inheritable in its own process

- **Status:** Accepted
- **Date:** 2026-12-25
- **Decided by:** Claude under Stewart's delegation (BL-878)
- **Changes:** how `WindowsCommandStart` of ADR-0321 passes on the three standard streams

## Context

A program inherits only handles that are inheritable in the process that starts it. `WindowsCommandStart` made inheritable copies of a command's streams for as
long as `CreateProcess` took. The command got a list of just these, but `Process.Start` gives its program every inheritable handle. So a program that another thread
started at that moment held the command's pipe, and snip read, or waited to write, until that program ended. Only a process that starts programs on several threads
is affected: a caller of the .NET API, or the tests. The lock that `Process.Start` takes is .NET's own, so snip cannot share it, and a lock of snip's would not hold back the caller.

## Decision

- The command starts suspended and inherits **placeholders**: inheritable copies of an event that nobody uses. In the suspended command each is closed and the
  stream is copied to the same number. Then the command runs. Another program can inherit only a placeholder, which holds nothing open.
- If a stream does not get its placeholder's number, more copies are made, up to 1000, and the others closed. If none gets it, the command is ended before it runs and the start fails.
- `system` and `exec` stay with `Process.Start`, whose lock keeps their pipes out of other programs that it starts.

## Alternatives

- **A suspended process as the command's parent** (`PROC_THREAD_ATTRIBUTE_PARENT_PROCESS`), holding the inheritable copies. Tried: the commands of 5 of the 8 race and
  cancellation tests did not work. It also starts two processes for each command, and the command is no longer snip's child, so whoever stops snip with its process tree misses it.
- **`CreateProcess` without inheritance, with the numbers of the streams chosen before.** Tried: the command got no streams.

## Consequences

- Windows does not document that a closed handle's number is given to the next one. It was so for each stream of some 100 starts each of the 64-bit and the 32-bit `cmd.exe` on Windows 11.
- If snip is killed in the moment before the command runs, the command stays suspended, as a child of snip.
- What the caller itself makes inheritable is out of reach: every program that `Process.Start` starts meanwhile gets it, also those of `system` and `exec`.
