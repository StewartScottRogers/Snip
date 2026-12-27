# ADR-0480: Through the .NET API no command starts a program whose end it could not see while the caller ignores SIGCHLD

- **Status:** Accepted
- **Date:** 2026-12-26
- **Decided by:** Claude under Stewart's delegation (BL-950)

## Context

In a .NET program that ignores `SIGCHLD`, Linux throws away how each of its children ended, and `Process.WaitForExit` never returns
(ADR-0417). `snip` and `snip-mcp` give the signal its default setting back. In the .NET API the setting is the caller's. Changing it
for the length of a call would not do: .NET installs no handler for a signal it found ignored, and the caller's own children would be
left as zombies meanwhile. How a program ended cannot be learned another way once the system has thrown it away.

## Decision

1. **Every start that .NET's `Process` waits for asks `ChildExitSignal.FindWaitRefusal` first** and starts nothing when it answers. It
   reads the setting with `sigaction` and leaves it as it is. The answer says why:
   `cannot run 'echo': this process ignores SIGCHLD, so the end of the program could not be seen`.
2. **Each command says it as it says that a program cannot be started:** `find -x` and `-X` report the message and exit 1,
   `search --pre` exits 2. `search -z` also reports an error and exits 2, where for a missing decompressor rg searches the file as it
   is: that would give a wrong result here without saying why.
3. **What works stays:** programs started and waited for with the C library (`snip data`'s pipes and `--prepipe`, `snip fuzzy`'s
   commands in a process group of their own) are not asked about.

## Consequences

Measured on Linux on 2026-12-26 in a container, a .NET program started with `SIGCHLD` ignored calling `SnipClient.RunAsync`; the signal
was still ignored after every call:

| Call | Result |
|---|---|
| `find a.txt -x echo`, `-X echo` | the message, exit 1 |
| `search --pre cat`, `search -z` | the message, exit 2 |
| `view --paging=always --pager=cat` | the file's text, exit 0; without `-pp` also bat's warning that the pager was not found |
| `data`, `system` | `(error)`, exit 0, as before |
| `fuzzy` at a terminal | `inappropriate ioctl for device`, exit 2: `stty` is not started, and fzf's message does not say why |
| `disk` at a terminal | the report, exit 0 |

- macOS was not measured; it uses the same call with its own signal number.
- A caller that sets `SA_NOCLDWAIT` with the signal's default handler loses its children the same way, and is not looked for. A
  process cannot inherit that flag.
