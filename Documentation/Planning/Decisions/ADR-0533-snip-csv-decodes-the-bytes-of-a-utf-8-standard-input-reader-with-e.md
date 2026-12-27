# ADR-0533: snip csv decodes the bytes of a UTF-8 standard input reader with -e

- Status: Accepted
- Date: 2026-12-27
- Decided by Claude under Stewart's delegation (BL-992)

## Context

csvkit 2.2.0 calls `sys.stdin.reconfigure(encoding=...)` with `-e` (`cli.py` line 276), so `-e` decodes piped input, and
bytes not in the encoding end the run with exit 1. snip csv took standard input as text already read as UTF-8 (ADR-0091):
`-e` did nothing there. A host hands a command a `TextReader`.

## Decision

- A `StreamReader` whose encoding is UTF-8, which is what `snip` hands over for a redirected standard input, is read as its
  underlying bytes and decoded with `-e`, as the Duff and Miller ports already take such a reader's bytes. No host or shared
  interface changes.
- Any other reader (the console, the MCP server's string, a caller's own reader) holds text its owner decoded: it is taken
  as it is, and `-e` is only looked up.
- The bytes are also what the sniffing sample peeks (`f.buffer.peek`), so a UTF-16 input is sniffed as csvkit sniffs it.
- `-e` replaces the second bullet of ADR-0091 for standard input. Line splitting is unchanged.
