# ADR-0426 — snip view copies the bytes of its input to an output that has bytes, and gives text to one that has none

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-953)

## Context

Undecorated, bat 0.27.0 writes the bytes of a file or of standard input as they are, whatever their encoding. snip view passed them through
the text of its `TextReader` and `TextWriter`, so every byte that is not UTF-8 became U+FFFD (EF BF BD) without a message: `snip view a > b`
damaged a Latin-1, UTF-16 or binary file. What a pager was given, and what it wrote to a pipe or file, were damaged too. The measurements are in
`Documentation/Product/Upstreams/Bat.md`, "Plain output (not a terminal)".

## Decision

- **Under a `StreamReader` or `StreamWriter` snip view uses the stream** (`StandardInputBytes`, `StandardOutputBytes`), as `snip search` does. The `snip` executable has them
  wherever a standard stream is redirected, and a pager's standard input is one. The writer is flushed before bytes go to its stream, so text and
  bytes keep their order.
- **A pager's standard output is copied as bytes** to an output that has a stream.
- **An output without a stream gets text, with U+FFFD for bytes that are not UTF-8.** That is the .NET API and the MCP server, whose results are
  strings, and the console's own writer. An error instead would keep an agent from reading a file with one stray byte. `snip --ai-help view` says so.
- **Decorated output stays text**, with U+FFFD, as bat's is.

## Consequences

- Standard input that is UTF-16 is now recognised by its byte order mark, so `-n`, `-r` and `-A` find its lines as in bat.
- A caller of the .NET API or the MCP server cannot copy a binary file with `snip view`; the executable can.
