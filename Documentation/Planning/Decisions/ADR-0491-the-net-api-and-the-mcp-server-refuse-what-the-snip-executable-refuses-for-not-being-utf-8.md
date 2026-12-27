# ADR-0491: The .NET API and the MCP server refuse what the snip executable refuses for not being UTF-8

- Status: Accepted
- Date: 2026-12-26
- Decided by Claude under Stewart's delegation (BL-976)

## Context

ADR-0468 checked arguments and the working folder in the `snip` executable only. .NET makes a relative path absolute from a working folder
read with U+FFFD, whichever host calls, so a program that used the .NET API in `d/bad` + `FF` read and rewrote the files of `d/bad` + U+FFFD,
and the MCP server showed them. An argument the .NET API gives can hold a byte that is not UTF-8 too, as a lone surrogate: `snip find` and
`snip search` write names that way, and .NET opens U+FFFD for it.

## Decision

Off Windows, `SnipClient` and `SnipToolCatalogue` ask `UnreadableNameRefusal` (`Shared/UnixPaths`) before they run a command, and the
executable asks it after it has read its command line's bytes. One list says which commands open by bytes (`disk`, `duplicates`, `find`,
`list`, `search`); every other command, also a new one, is refused.

- The .NET API gives exit code 2 and ADR-0468's line on standard error. The MCP server gives the same as a tool error.
- The working folder is the host program's, read on every call, since it can change between calls.
- A call with standard input only, or with full paths only, is refused too in such a folder, as at the command line: only each upstream's
  parser knows which arguments are paths.

Making the hosts change the working folder was rejected: it is the whole process's, and a library must not move its caller.

## Consequences

- An MCP server started in such a folder answers only `disk`, `duplicates`, `find`, `list` and `search`. Start it elsewhere.
- A caller that runs a command through `ISnipCommand` itself, without one of the three hosts, is not checked.
- Names a command reads from a file or standard input are ADR-0481's and ADR-0447's, not this check.
- On macOS nothing was measured: APFS refuses such names.
