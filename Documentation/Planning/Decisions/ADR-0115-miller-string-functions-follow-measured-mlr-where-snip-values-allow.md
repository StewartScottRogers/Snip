# ADR-0115: Miller's string functions follow measured mlr where snip's values allow

- Status: Accepted; for `snip data`, bytes that are not UTF-8 are kept by ADR-0420; what it says of .NET's regular expressions is replaced by ADR-0263
- Date: 2026-12-17
- Decided by Claude under Stewart's delegation (BL-197)

## Context

BL-197 ports Miller 6.24.0's String class (`pkg/bifs/strings.go`, `regex.go`, `base64.go`,
`hex.go`, `pkg/lib/regex.go`, `pkg/lib/latin1.go`; BSD-2-Clause) into
`Snip.Miller.Dsl.Functions.UnitLibrary/String`. Measured on the pinned mlr with
`mlr -n put 'end{print ...}'`, a few answers cannot be carried by snip's `MillerValue`, or by a
function that must return a value:

- `base64_decode` and `hex_decode` give a `bytes` value, which `print` writes as lowercase hex
  (`base64_decode("aGVsbG8=")` prints `68656c6c6f`, `typeof` is `bytes`). `MillerValueKind` has no bytes.
- `utf8_to_latin1("é")` writes the single byte 0xE9; snip's strings hold characters, not bytes.
- `leftpad("a", 5, "")` (and `rightpad`) never returns: Go's loop adds an empty pad forever.
- A pattern that does not parse (`sub("abc", "(", "x")`) stops mlr with
  `mlr: error parsing regexp: missing closing ): ``(``` and exit 1.
- `Mlrval.String()` of a map or array with members is multi-line JSON, which functions such as
  `format`, `leftpad`, `substr` and `clean_whitespace` would splice into their result.

## Decision

- The decoders give the hex text as a string: it prints exactly as mlr's bytes value does;
  only `typeof` differs (`string`, not `bytes`) until `MillerValue` gains a bytes kind.
- `utf8_to_latin1` keeps a U+0080..U+00FF character as that character and gives `(error)` above
  U+00FF, as mlr does; the bytes written differ only in the output encoding.
- An empty pad pads with nothing, so the input comes back unchanged instead of hanging.
- A pattern that does not parse throws `MillerRegexException` carrying mlr's message (Go's wording for
  unbalanced parentheses and brackets, .NET's otherwise); the evaluator prints it and exits 1.
- An empty map or array reads as `{}` or `[]`, as measured; one with members gives `(error)` where
  mlr would splice JSON, since the JSON writer lives in another library.
- Patterns run on .NET's `Regex` after Miller's delimiter handling (`"..."`, `/.../`, the `i` suffix)
  and with Go's `(?P<name>` written as .NET's `(?<name>`; matching skips an empty match where the
  previous match ended, as Go's `FindAll` does.

## Consequences

`snip data` gives mlr's bytes for every measured string-function case except the four above; each is
pinned by a unit test that names this ADR. A bytes kind in `Snip.Miller.Records` would close the first.

## Update (BL-201)

Since BL-248 gave `MillerValue` a bytes kind, the decoders give a bytes value (`typeof` is `bytes`,
and `base64_decode("")` is empty bytes), the encoders encode a bytes value's own bytes, and the
Latin-1 conversions leave bytes as they are, all as measured on mlr 6.24.0. The first exception
above is closed.
