# ADR-0242: A Miller separator byte outside valid UTF-8 is held as a lone surrogate

- Status: Accepted; for `snip data`, bytes that are not UTF-8 are kept by ADR-0420
- Date: 2026-12-22
- Decided by Claude under Stewart's delegation (BL-621)

## Context

This refines ADR-0088, under which `SeparatorNames.Resolve` decoded the escapes one by one.

In a separator argument, Go's `\xHH` and `\ooo` give bytes, and Snip holds separators as text. Turning each byte into
the character of the same number wrote USV's separators (`\xe2\x90\x9f`, `\xe2\x90\x9e`) as three characters each and
never found them in input. Bytes must be read together as UTF-8, but an argument may also give bytes that are not valid
UTF-8, which .NET text cannot hold as they are.

Measured with mlr 6.24.0:

- CSV Lite, DKVP and NIDX write any separator's bytes as they are: `--ofs '\xff'` writes `FF`.
- CSV takes a separator of exactly one byte and uses the byte's value as a code point. `--ofs '\xff'` writes U+00FF
  (`C3 BF`) and `--ifs '\xe9'` splits at `é`, but `é`, `\u00e9`, `\xc3\xa9` and `\xe2\x90\x9f` are refused with
  `mlr: for CSV, OFS can only be a single character` (`IFS` for input).

## Decision

`SeparatorNames.Resolve` decodes the escapes to bytes and reads the result as UTF-8. A byte that is no part of a valid
character becomes the lone surrogate 0xDC00 above it: U+DC80 for `80` to U+DCFF for `FF`. The CSV reader and writer
accept one ASCII character or one such surrogate, whose byte value is the character they use, and refuse the rest.

The byte's own character (U+00FF for `FF`) was rejected because CSV could not then tell `\xe9` from `é`, and U+FFFD
because it loses the byte.

## Consequences

USV and separators given as UTF-8 bytes match mlr in every format, and CSV accepts and refuses the separators mlr does.
A separator byte outside valid UTF-8 still differs outside CSV: output writes U+FFFD, and input, which ADR-0141 decodes to
U+FFFD, does not match it. Closing that needs Miller's text to carry bytes.
