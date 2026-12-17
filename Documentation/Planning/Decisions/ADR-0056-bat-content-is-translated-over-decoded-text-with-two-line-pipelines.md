# ADR-0056 — bat's content handling is translated over decoded text, as two line pipelines

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-115)

## Context

`Snip.Bat.Paging.UnitLibrary/Content` ports bat 0.27.0's `-A`/`--nonprintable-notation`, binary
detection and `--binary`, `--tabs`, `--strip-ansi` and `--sanitize` from `src/preprocessor.rs`,
`src/vscreen.rs` (the escape sequence scanner), `src/input.rs` (content type and line reading) and
`src/printer.rs`. bat runs these over UTF-8 bytes and Rust `str` byte offsets; .NET strings are
UTF-16. Every expected answer was measured from the pinned bat 0.27.0 binary (ADR-0002).

## Decision

- **Two pipelines, as bat has two printers.** `PlainLineRenderer` is bat's SimplePrinter (no
  decorations, no colour): `-A` drawing, else `--sanitize`, else the line's bytes untouched, so
  binary content and tabs pass through and `--strip-ansi` has no effect, as measured.
  `DecoratedLineContent` is the content half of bat's InteractivePrinter: `-A`, else nothing for
  binary (or empty) input unless `--binary=as-text`, else the decoded line, sanitized or else
  stripped; `TabExpander` then expands tabs per highlighted stretch with a carried cursor. The
  printer's re-emission of active ANSI attributes (vscreen) and the binary warning line belong to
  the printer and decorations, not here.
- **`-A` works on bytes; the rest works on decoded text.** `NonprintableRenderer` walks the bytes
  with `Rune.DecodeFromUtf8`, which splits malformed input as Rust's `utf8_chunks` does; every
  other step runs on the decoded string. Each byte test bat makes (`0xC2 0x9B`, `0xE2 0x80 0x8B`,
  ...) is the same test on the decoded character, so the scanner and sanitizer match on
  characters through `SearchValues<char>`, which also keeps each method under the complexity gate.
- **The tab cursor counts UTF-8 bytes**, as bat's does (`é` advances it by 2), measured.
- **Strip-ansi resolution takes the syntax as a flag.** `Auto` strips unless the syntax is Plain
  Text; which syntax applies is Snip.Bat.Syntax's question, so the caller passes the answer.

## Consequences

The command wires the content type from `ContentInspector`, the lines from `ContentLines`, and the
per-line call to whichever pipeline its decorations choose. `--sanitize=auto` and the default tab
width are resolved by the command-line task, which passes the outcome in `ContentOptions`.
