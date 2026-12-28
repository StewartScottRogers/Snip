# ADR-0514 — On Windows snip fuzzy ends a cancelled command as fzf does: the shell alone, or CTRL_BREAK to its group

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-740)

## Context

Snip ran every child in its own process group on Windows and cancelled by killing the process tree. fzf 0.76.0
(`src/util/util_windows.go`, MIT) asks for a process group (`CREATE_NEW_PROCESS_GROUP`) only for previews, `reload`,
`FZF_DEFAULT_COMMAND` and background transforms, and only when the shell is `pwsh`, Nushell or one it does not know. `cmd`, the
default, and `powershell` get none. To cancel, it sends a group `CTRL_BREAK`; a child without a group, or a group the event
cannot be sent to, is killed alone.

Measured with the pinned fzf in a console of its own, for preview, `reload` and `FZF_DEFAULT_COMMAND` alike:

| Shell | What the command started | Left running after the cancel |
|---|---|---|
| `cmd`, `powershell` | a program, shell running or exited | the program |
| `sh`, an unknown shell | a program, shell running or exited | nothing |
| an unknown shell | a program that handles `CTRL_BREAK` | the program |
| an unknown shell | a program in a process group of its own | the program |

## Decision

- **Snip does the same.** On Windows a request with `NewProcessGroup` sets `ProcessStartInfo.CreateNewProcessGroup` and is
  cancelled with `GenerateConsoleCtrlEvent(CTRL_BREAK_EVENT, child)`. Every other child, and one whose event fails, is killed
  alone, not as a tree. This leaves more running than Snip did with `cmd` and `powershell`, as fzf leaves it.
- **The event is only sent while the child's handle is open.** For an ID that no process has, `GenerateConsoleCtrlEvent` fails
  and still delivers the event to every process of the caller's console (measured). The open handle keeps the ID in use; for a
  child that has exited and left its group empty, the call succeeds and reaches nobody (measured).

## Consequences

- After the finder has cancelled a `cmd` command, what that command started runs until it ends by itself.
- On Linux and macOS nothing changes (ADR-0302).
