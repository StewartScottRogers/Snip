# ADR-0186 — a command of fzf's finder with a process group of its own starts through posix_spawn

- **Status:** Accepted
- **Date:** 2026-12-22
- **Decided by:** Claude under Stewart's delegation (BL-496)

## Context

fzf starts a preview, a `reload` and the like in a process group of their own and ends them by killing the group. With
`--preview 'sleep 985 & echo x'` the `sleep` ends with fzf 0.76.0, though its shell exited long before. `Process.Kill` with its whole
tree finds a process through its parent, so it missed that `sleep`: measured in WSL, it kept running. `Process` cannot make a group off
Windows, and `setpgid` from the finder comes too late, because `Process.Start` returns after the child has become its program.

## Decision

- **`UnixProcessGroupChild`** starts such a command with libc's `posix_spawnp`, which can make the group, and kills the group. A command
  that fzf leaves in its own group, and every command on Windows, still starts through `Process`.
- **Kill only while the ID is the finder's.** A process ID can pass to another process once its owner is reaped. The group's leader is
  therefore waited for without being reaped, and reaped only when nothing can kill the group any more.
- **Not** `setsid` or `perl` as a go-between: neither is on every system, and a new session would take the terminal from the command.
  **Not** a marker variable to find the processes by: the command would see it.

## Consequences

`Snip.Fzf.Process.IntegrationTests` pin it on Linux, neighbours included. macOS was not run: `WNOWAIT`, the one number that
differs there, is unchecked. A process that leaves the group, as with `setsid`, outlives the finder, as it does with fzf.
