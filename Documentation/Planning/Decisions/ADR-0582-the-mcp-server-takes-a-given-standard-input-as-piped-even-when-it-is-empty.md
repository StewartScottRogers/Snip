# ADR-0582 — The MCP server takes a given standard input as piped, even when it is empty

- **Status:** Accepted
- **Date:** 2026-12-29
- **Decided by:** Claude under Stewart's delegation (BL-1018)

## Context

ADR-0581 made the .NET API take a given `""` as empty piped input, and left the MCP server as it was: a call that gave
`"standardInput": ""` and a call that left it out both got an empty `StringReader`. `search` without a path takes that as no
standard input and searches the working folder. An agent whose text happens to be empty so searched files it did not mean to,
where empty input piped into `snip search TODO` is searched and ends with exit code 1.

## Decision

- A call that has `standardInput`, `""` included, gives the command a `PipedTextReader`.
- A call that leaves it out gives the command an empty `StringReader`, as before, so a `search` without a path searches the folder.
- A `standardInput` that is `null` or anything but a string is refused, as before.
- The tool's input schema says what a left-out and an empty `standardInput` each mean.

In neither case is the server's own standard input, which carries the protocol, given to a command.

## Why

The hosts answer alike for the same input, and a call never reads more files than the command line does for it. A `null` is not
taken as left out: the schema says `standardInput` is a string, and refusing it reads nothing.

## Consequences

A client that sent `""` to mean none now has its `search` without a path read the empty input.
