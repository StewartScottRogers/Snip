# ADR-0432 — snip view reads standard input as it arrives, as bat does, and stops waiting for it when the run is cancelled

- **Status:** Accepted
- **Date:** 2026-12-24
- **Decided by:** Claude under Stewart's delegation (BL-773)

## Context

snip view read all of standard input before it printed anything, so `tail -f file | snip view` showed nothing. bat 0.27.0 prints each line when it
is there. How far it reads ahead is in `Documentation/Product/Upstreams/Bat.md`, "Standard input as it arrives" (`src/input.rs`, MIT, and measured).

## Decision

- **`ContentLines` reads a line when it is asked for**, through `BufferedContent`, a buffer of 8 KiB as bat's. The content type comes from the
  first read, or from the first line when that is longer, so the same bytes can count as binary or as text by how they arrive. That is bat's own.
- **Everything printed is flushed before each read**, and only then. A pager gets each line too, and a large input costs one flush for each 8 KiB.
- **Each `-` goes on where the one before it stopped.** Without `-r` that is the end; `-r 1:1 - -` prints the first and the third line, as bat does.
- **`-u` prints pieces of a line of standard input as they come**, after the first line, as bat does. A file is all there, so its lines stay whole.
- **A cancelled run stops waiting** (`CancellableCalls`, ADR-0381) and throws `OperationCanceledException`. The read itself is told to stop,
  so a stream that can stop keeps no thread. A stream that cannot keeps one until its other end writes or closes; nothing in .NET can end that.
- **A line has no limit but the longest array, about 2 GB**, and a longer one is an error, exit 1. bat goes on until the memory is full.
- **Files are still read whole.** They do not wait, and `DiskBatFiles` keeps their error texts.

## Consequences

- An input that never ends can be followed, and takes memory for its longest line alone.
- Through the .NET API and the MCP server standard input is text that is all there, so nothing waits for it.
- Input that cannot be read is reported as `[bat error]` and the next input is printed. Before, it ended snip with an unhandled exception.
