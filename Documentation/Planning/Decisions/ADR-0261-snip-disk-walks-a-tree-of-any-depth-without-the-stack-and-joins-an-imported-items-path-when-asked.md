# ADR-0261 — snip disk walks a tree of any depth without the stack, and joins an imported item's path when asked

- **Status:** Accepted
- **Date:** 2026-12-23
- **Decided by:** Claude under Stewart's delegation (BL-657)

## Context

.NET ends the process when a stack is full, and nothing can catch that: one crafted file given to `-f` ended the MCP server. Measured
on 2026-12-23 with the console host on Windows: `-f` overflowed at 5,000 directories inside each other, and so did a `--sequential`
scan of 5,000 real ones. `--db` and `--depth` recursed too, but still finished at 5,000. gdu 6.0.0 handled each tree it was run on.

gdu's `-f` has a limit of its own: 10,000 arrays and objects open inside each other, then `exceeded max depth`.

An imported or stored item also kept its whole path. The paths of a deep tree, or of many files below one long name, add up to
the square of the file's size.

## Decision

- The JSON parser, the import and its totals, the rows for `--db` and the listing for `--depth` keep what is open on the heap.
- `GoJsonParser` refuses the 10,001st open array or object with gdu's message, at the place gdu does.
- A `--sequential` scan runs each directory as a task of its own and waits for it, so it still reads one at a time.
- An item read from an export or a database keeps its name and joins its path from the directories above it when asked. `--top` asks
  only for the files it lists. A scanned item keeps its path, which the system has already limited.
- Totals of entries' disk usage wrap around as gdu's int64 does; .NET's checked `Sum` ended the run with an exception.

## Consequences

- Reading an export or a database takes time and memory in line with its size.
- A `--depth` listing prints every item's path, as gdu's does, so a deep tree's listing is far larger than the export it came from, and
  snip builds it in memory before it prints it.
