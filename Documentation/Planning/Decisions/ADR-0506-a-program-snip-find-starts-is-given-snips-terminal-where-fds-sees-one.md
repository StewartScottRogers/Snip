# ADR-0506: A program snip find starts is given snip's terminal where fd's sees one

- Status: Accepted
- Date: 2026-12-27
- Decided by Claude under Stewart's delegation (BL-977)

## Context

`snip find` read each command's output and error through pipes, so an editor or pager started by `-x` or `-X` saw no terminal. Measured
with fd 10.5.2 under a pseudo-terminal on Linux:

| Mode | Standard input | Standard output and error |
|---|---|---|
| `-X` (any `--threads`), `-x` with one thread | snip's own | snip's own, terminal, file or pipe |
| `-x` with several threads, also for one result | `/dev/null` | pipes, written whole when the command ends |

## Decision

- **A command that is not written whole is given the terminal** where snip's standard output or error is one, each stream on its own.
  `ProcessStandardStreams.TryHandToProgram` says which writers those are. Only the `snip` executable notes them, so the .NET API and the
  MCP server get the output through their own writers, whatever they are.
- **A file or a pipe still goes through a pipe of snip's**, though fd hands those over too. A program started through .NET's `Process`
  has `SIGPIPE` ignored (`KnownDifferences.txt`, BL-741), so given the pipe itself, `find -x cat | head -1` would print `cat`'s
  "Broken pipe" for every result left. The bytes that arrive are the same either way (ADR-0474).
- **A command written whole has an empty standard input**, as under fd. It read snip's own before.
- On a Windows console the output is first set to act on escape sequences, as fd leaves it (ADR-0450).

## Consequences

- A command that asks whether its output is a file or a pipe is told "pipe" for a redirected file, where under fd it is a file.
- At a terminal the command's bytes no longer pass through snip: a Windows console reads them in its code page, as under fd.
- `FdExecTerminalDifferentialTests` compares both under a pseudo-terminal, the terminal's modes too. Only Linux was measured; on Windows
  and macOS the handover was not compared with fd.
