# ADR-0298: snip data takes the pipe of an MSYS terminal for a terminal, by its name

- Status: Accepted
- Date: 2026-12-23
- Decided by Claude under Stewart's delegation (BL-734)

## Context

MSYS2, Git Bash and Cygwin give a Windows program a console through ConPTY. With `MSYS=disable_pcon`, or a version too old for
ConPTY, they give it a named pipe such as `\msys-1888ae32e00d56aa-pty0-to-master` and show in the window what it writes there.
`Console.IsOutputRedirected` is then true, so `snip data` wrote control characters in the data to the terminal as they were, where
mlr writes them as text.

mlr 6.24.0 was measured on 28 pipes, each with a name of its own. It takes a pipe for a terminal when its name, split at hyphens, is
`\msys` or `\cygwin` (or either after `\Device\NamedPipe`), something not empty, a part starting with `pty`, `from` or `to`, and
`master`. Case counts, and anything may follow after another hyphen, as in `-nat`.

## Decision

- `WindowsPipeName.IsMsysTerminal` in `Snip.StandardStreams` accepts exactly those names, so a pipe that only resembles one keeps
  every byte. Any program can give its pipe such a name; it then gets control characters as text, as from mlr.
- `MsysTerminal.IsWrittenToBy` asks only about a writer over the stream the `snip` executable opens for a redirected output. The
  .NET API and the MCP server give writers of their own, so for them the answer stays no.
- Only a pipe is asked for its name, because a file on a disk can have such a name. The name goes into a buffer of a fixed size, and
  its length is checked against that buffer.
- **The question is given up after five seconds.** Windows holds it back while a read or write waits on the same open pipe
  (measured), which can be for ever. A pipe that does not answer is not a terminal: nothing reads from the one MSYS gives for output.

## Consequences

- In mintty with `MSYS=disable_pcon`, `snip data` and mlr write the same bytes.
- Only `snip data` asks. The other commands still take such a window for a pipe (BL-738).
