# ADR-0544: One UnixSpawn in Shared/ProgramStart calls posix_spawn for every port

- Status: Accepted
- Date: 2026-12-27
- Decided by Claude under Stewart's delegation (BL-920)

## Context

fzf (ADR-0302), gdu (ADR-0312) and Miller (ADR-0321) each declared `posix_spawn`, because ports may not reference each other (ADR-0004).
The three copies differed in how they took texts: fzf's and Miller's turned a byte that is not UTF-8 into U+FFFD, and all of fzf's and
Miller's cut a text short at a NUL.

## Decision

- `Snip.ProgramStart.UnixSpawn` is the only declaration. It goes in `Shared/ProgramStart`, which the three ports already reference,
  not in a new library.
- It takes the file and the arguments from `argv[0]` on apart, and each port says what differs: its streams or `/dev/null`, a working
  directory, a new process group, and whether no signal stays blocked. `SIGPIPE` always gets its usual effect.
- It asks `SideEffectGate` itself, after the port has asked: no start through it can be ungated.
- Every text goes as `PathBytes` holds it, so a byte that is not UTF-8 reaches the program. A text with a NUL is `EINVAL`, as Go
  answers it, and nothing starts.
- It gives back the system's error number and does not wait; each port waits as before.

## Consequences

- fzf and Miller now pass bytes that are not UTF-8 as they are, and refuse a NUL they used to cut a text at.
- fd and bat still start through .NET's `Process`, and so do fzf's children without a process group of their own, gdu's waited-for
  programs and every start on Windows. There a program may see its full path as `argv[0]` (ADR-0380). The follow-up tasks of BL-920
  move those.
