# ADR-0302 — snip fuzzy starts a command in its own process group with posix_spawn, and kills the group only while its shell is unreaped

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-496)

## Context

fzf 0.76.0 starts previews, `reload`, `FZF_DEFAULT_COMMAND` and background transforms in a process group of their own on Unix, and
cancels them with `kill(-group, SIGKILL)` (`src/util/util_unix.go`). Snip killed the process tree with `Process.Kill`, which finds
children through their parents, so `sleep 985 & echo x` left the `sleep` running once its shell had exited.

The BCL cannot make the group on .NET 10: `ProcessStartInfo` has no such option on Unix, and `Process.Start` returns after the
program has begun, when `setpgid` is refused. `setsid` is not on macOS and also takes the terminal away. A wrapping shell's
`set -m` gives the group to a grandchild, whose ID Snip does not learn.

A group kill by number is dangerous when the number is stale: the system may have given it to another program.

## Decision

- **On Linux and macOS, a request with `NewProcessGroup` is started with the C library's `posix_spawn`**
  (`POSIX_SPAWN_SETPGROUP`), through pipes that no other child inherits. Everything else, and every child on Windows, still goes
  through `System.Diagnostics.Process`.
- **The group is killed only while its shell is unreaped.** `waitid` with `WNOWAIT` tells when the shell has exited without freeing
  its ID; it is reaped when its output has ended too, or after the kill. Until then no other process or group can get that ID.
  The kill and the reap exclude each other with a lock.
- **Never signalled:** Snip's own group, the IDs 1, 0 and below, and a shell that `waitid` says is no longer Snip's child (something
  else reaped it).
- **Cancelling kills before it returns,** also when a cancelled read ends the run before the token's own callback has begun.
- **As fzf, and measured on it:** a process that moved to a group of its own is left, and so is what a command that has completed
  left in the background.

## Consequences

- One thread waits for each running shell in a group. A shell that has exited stays a zombie while a background process holds
  its output open.
- In a program that ignores `SIGCHLD` and uses the .NET API, .NET or the system may reap the shell. Its group is then not killed. The
  `snip` executable gives the signal its default setting back first (ADR-0417).
- On Windows, a background process whose parent has exited still outlives a cancelled command. fzf sends the group
  `CTRL_BREAK` there (read in its source, not measured).
