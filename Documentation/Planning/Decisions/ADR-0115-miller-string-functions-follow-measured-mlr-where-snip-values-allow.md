# ADR-0115: Miller's string functions follow measured mlr where snip's values allow

- Status: Accepted; for `snip data`, bytes that are not UTF-8 are kept by ADR-0420; what it says of .NET's regular expressions is replaced by ADR-0263; what it says of maps and arrays with members, and of a bytes kind, is replaced by the updates below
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

## Update (BL-665)

Measured with mlr 6.24.0, and now the same in snip:

- **A map or array with members reads as its JSON text**, as `Mlrval.String()` gives it, in `clean_whitespace`, `format`, `leftpad`, `rightpad`, `substr`,
  `substr0` and `substr1`. Since ADR-0265 the writer of that text is in `Snip.Miller.Records`, so the reason to give `(error)` is gone. Whitespace inside
  the text stays as it is. A text longer than a .NET string can be stops the run with a message, as in the function `string`.
- **`latin1_to_utf8` and `utf8_to_latin1` go into maps and arrays**, at any depth, and give a copy: strings are converted, keys and other values stay,
  and a string that is not Latin-1 is `(error)` in its own place. The verbs of those names change only the string fields of a record.
- **The words `true` and `false` become booleans** wherever a program's or a verb's text is inferred: `clean_whitespace` and its verb, `splita`, `splitnv`,
  `splitkv`, `unformat`, `put -s` and `fill-empty -v`, also with `-S`. A field that is read stays a string. `MillerTypeInferrer` has a function for each.
- With `-O`, `clean_whitespace(" 010 ")` is the int 8, since those functions infer as the main flags say.
