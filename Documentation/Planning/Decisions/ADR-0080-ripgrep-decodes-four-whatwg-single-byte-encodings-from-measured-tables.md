# ADR-0080 — ripgrep's searcher decodes the four WHATWG single-byte encodings .NET lacks from tables measured from rg

- **Status:** Accepted
- **Date:** 2026-12-17
- **Decided by:** Claude under Stewart's delegation (BL-081)

## Context

ADR-0037 maps every WHATWG label `rg -E` accepts to a .NET encoding, but .NET (its code-page
provider included) has no decoder for ISO-8859-10, ISO-8859-14, ISO-8859-16 or x-user-defined, so
their twelve labels answered `unknown encoding` where rg 16.0.0 searches. The base class library
offers no primitive for them, and no package may be added.

## Decision

- Each is a hand-written single-byte `System.Text.Encoding`, `SingleByteEncoding`, in
  `Snip.Ripgrep.Searcher.UnitLibrary/Search/SingleByteEncodings`: bytes 0x00-0x7F are ASCII and bytes
  0x80-0xFF are a 128-character table. `WhatwgSingleByteEncodings.Find` gives the table for a WHATWG
  name, and `EncodingLabels` asks it before .NET's code pages (their rows carry code page 0).
- The tables are measured from the pinned rg 16.0.0, not typed from memory: a file of bytes 0x80-0xFF,
  one per line, searched with `rg -E <name> -N ''`, gives each byte's code point. In the three ISO
  encodings bytes 0x80-0x9F are the C1 controls; x-user-defined maps 0x80 + n to U+F780 + n. These
  are WHATWG's index files.
- Encoding (never used by a search) gives each table character its byte back and `?` for any other,
  as .NET's own single-byte encodings do by default.

## Consequences

`snip search -E` accepts every WHATWG label rg 16.0.0 accepts except the replacement encoding's,
which rg refuses too, and the "until BL-081 lands" gap in ADR-0037's consequences is closed.
