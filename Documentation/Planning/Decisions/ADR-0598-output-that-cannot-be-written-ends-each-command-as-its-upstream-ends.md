# ADR-0598 — Standard output that cannot be written ends each command as its upstream ends

- **Status:** Accepted
- **Date:** 2026-12-31
- **Decided by Claude under Stewart's delegation**

## Context

Off Windows, `snip` writes standard output with libc's `write` (ADR-0185). A failure other than a gone reader, such as a full
disk, ended most commands with an unhandled `IOException` and exit code 134. Each pinned upstream was measured on Linux with
standard output on `/dev/full`: they differ in exit code (0, 1, 2 or 120) and in words, several saying nothing.

## Decision

- A reporting stream (`OpenOutputReportingGoneReader`, what `snip` gives a command for a redirected output) throws
  `OutputWriteFailedException`. A broken pipe is `OutputReaderGoneException`, as before.
- Any other standard stream drops what it cannot write: standard error has nowhere to complain to.
- `Snip.Console` catches the exception once and ends with the upstream's words and exit code, by the command's name
  (`UnwritableOutput`). The .NET API and the MCP server give commands writers of their own, so none of this reaches them.
- `snip`'s own options end with exit code 2 and `snip: standard output: <reason>`.

## Consequences

- A command that catches the `IOException` itself keeps its own answer; `snip search` still ends a search quietly (a task).
- The host knows the command's name, not how far it got, so words that name a file or vary with the output's size are not
  matched; `KnownDifferences.txt` lists them. csvkit's words are those of the Python in the measuring image.
