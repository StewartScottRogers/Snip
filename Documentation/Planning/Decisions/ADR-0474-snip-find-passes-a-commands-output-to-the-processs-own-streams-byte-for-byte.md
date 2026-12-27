# ADR-0474: snip find passes a command's output to the process's own streams byte for byte

- Status: Accepted
- Date: 2026-12-26
- Decided by Claude under Stewart's delegation (BL-973)

## Context

The output of a `-x` or `-X` command was decoded as UTF-8 onto the host's writer (ADR-0025), so every byte that is not UTF-8 became
U+FFFD: `snip find -e gz -x zcat {} > out` wrote a broken file. fd's commands inherit its streams.

## Decision

`ProcessStandardStreams.FindStreamOf` says which stream of the process a writer is over. Where there is one, the command's bytes are
written to it, after the writer is flushed. Where there is none, they are decoded as before. There is one for a redirected standard
output or error on every system, and for a terminal off Windows. There is none for a Windows console, which takes text, nor for a
writer of the caller's own, as the .NET API and the MCP server give. Windows' redirected standard error is a stream of `Console`'s own
type, so `OpenError` notes the ones it opens.

Rejected:

- **Letting the command inherit snip's streams**: it changes how commands are started and what a terminal is sent (ADR-0185); the
  missing terminal is a task of its own.

## Consequences

- `snip find` still reads each command's output through a pipe, so a command does not see a terminal where fd's sees one.
