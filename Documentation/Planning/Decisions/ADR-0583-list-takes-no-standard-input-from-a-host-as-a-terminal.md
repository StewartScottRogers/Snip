# ADR-0583 — list takes no standard input from a host as a terminal

- **Status:** Accepted
- **Date:** 2026-12-29
- **Decided by:** Claude under Stewart's delegation (BL-1019)

## Context

`snip list` without a FILE lists `.` when standard input is a terminal, and otherwise reads names from standard input, as eza
does. The .NET API and the MCP server always give a command a reader, so through them a `list` without a file and without a
standard input read no names, listed nothing and ended with exit code 0, which reads as an empty folder. A plain empty
`StringReader` stood for no standard input (ADR-0581, ADR-0582), and nothing says that such a reader was not piped to a command.

## Decision

- `Snip.Command.Abstractions` has `NoStandardInputReader`, an empty `StringReader`. The API gives it for `null`, the MCP
  server for a call that leaves `standardInput` out.
- `list` takes it as a terminal where nothing is typed: without a FILE it lists the working folder. With `--stdin` it reads
  names all the same, and there are none.
- A given text, `""` included, is a `PipedTextReader` and is read as names, as before.
- The command line is not changed, and no host gives a command the process's own standard input.

## Why

The working folder is what `snip list` lists where nothing is piped to it, and what a `search` without a path already searches
through the two hosts. A type of its own says which reader means none, so that another `StringReader` a caller of the
command makes is still read.

## Consequences

- A caller that omitted the argument and got nothing from `list` now gets the working folder's listing.
- `fuzzy -f` without a standard input still matches nothing through the hosts, where at a terminal it matches the files of the
  working folder. That is a task of its own.
