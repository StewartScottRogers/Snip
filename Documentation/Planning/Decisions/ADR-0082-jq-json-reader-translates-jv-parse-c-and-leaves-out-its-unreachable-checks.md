# ADR-0082 — jq's JSON reader translates jv_parse.c and leaves out its unreachable checks

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-210)

## Context

`Snip.Jq.Json` reads JSON text as jq-1.8.2 does (ADR-0081). jq is MIT, so its parser
(`src/jv_parse.c`) and input loop (`jq_util_input_next_input` in `src/util.c`) may be translated.
Each library is held to 100% line and branch coverage. Some checks in `jv_parse.c` can never fire
because the scanner takes a finished top-level value before the next structural byte. Three
behaviours sit between the reader and the wiring: Windows text-mode input, a malformed byte order
mark, and the `--seq` resync.

## Decision

- `JqJsonParser` is a translation of `jv_parse.c`, split into small classes (scanner, whole-value
  tokens, stream tokens, string and literal tokens) so no method passes the complexity gate. Its
  columns count bytes, as jq's do.
- Checks that cannot fire are left out, each with a comment saying why: "Expected escape character
  at end of string", "',' not as part of an object or array" (both parsers), "':' should follow a
  key", two `'}'` checks in the stream parser, and the scalar terms of the truncation test. No input
  reaches them, so leaving them out changes no output.
- Number literals keep decNumber's canonical text, written from measurement (`1.5E+3`, `1.00`,
  `0E+5`, `1E-7`). `nan`, `snan`, `inf`, `infinity` and an adjusted exponent past 999999999 give a
  number with no literal, which jq prints from the double.
- The `--seq` "need RS to resync" error does not wait for an RS: `jv_parse.c` sets the wait and
  then resets the parser, which ends it. jq-1.8.2 behaves this way when measured.
- A malformed byte order mark outside `--seq` ends the input after its error. `jv_parse.c` would
  give the same error on every call, but jq stops at the first parse error anyway.
- `JqTextModeInput` holds what the Windows build's text-mode input does (CR LF becomes LF, Ctrl-Z
  ends the input), as measured. The wiring applies it on Windows to files always, and to standard
  input unless `-b` is given.
- `JqInputReader` takes each input's bytes in order and reads them as one stream, as jq does:
  measured, `[1,` then `2] 3` then `4` read as `[1,2]` and `34`.

## Consequences

Every message, line and column is pinned by unit tests measured from the pinned binary. A future
change to `jv_parse.c` that makes a left-out check reachable has to add it back with a measured test.
