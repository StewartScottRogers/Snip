# ADR-0526: snip data reads and writes DCF as mlr does, clearsigned input included

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-622)

## Context

mlr 6.24.0 reads DCF (Debian control files) with `control.ParagraphReader` of `pault.ag/go/debian` 0.21.4, which takes the signed
text out of an OpenPGP clearsigned input with `clearsign.Decode` of `github.com/ProtonMail/go-crypto` 1.5.2. Debian's `.dsc`,
`.changes` and `InRelease` files are clearsigned, so this is ordinary input.

Licences, confirmed before the sources were read (ADR-0003): `pault.ag/go/debian` is MIT (its `version` part, not used, is BSD-3-Clause),
`go-crypto` is BSD-3-Clause, Miller is BSD-2-Clause.

## Decision

- `Formats/Dcf` reimplements the paragraph rules and the clearsign rules. No package, and no signature is checked, as in mlr.
- What mlr does, measured, is kept, the odd parts included: comment flags and separators are ignored, a repeated name takes its last
  value in each place, a byte order mark is part of the first name, a value of several lines ends in a line feed, and no type is inferred.
- A clearsigned input is held in memory whole before its first record, as in mlr, since a broken one gives no record.
- `DcfRecordReader` is an `IListReadingRecordReader` whose `HasReadList` is always false: it needs that interface's count of records
  lost to an error, which `NR` counts.

## Consequences

- Output is not flattened for `--odcf` (`AutoFlattenRule`): a map is written as its multi-line JSON.
