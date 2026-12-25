# ADR-0126: Miller's reshape verbs parse in two steps and keep one field per name

- Status: Accepted; what it says of .NET's regular expressions is replaced by ADR-0263
- Date: 2026-12-18
- Decided by Claude under Stewart's delegation (BL-170)

## Context

BL-170 ports mlr 6.24.0's `reshape`, `nest`, `unsparsify`, `fill-down`, `fill-empty` and `sec2gmt`
into `Snip.Miller.Verbs.Reshape`, translated from `pkg/transformers` at tag v6.24.0 and measured on
the pinned mlr. The wiring task (BL-176) composes the verbs, so it needs one way to find each verb,
parse its flags and build it. Some of mlr's behaviour cannot be carried by the shared records
library (ADR-0075) as it stands, and two corners of mlr crash.

## Decision

- **Contract.** `ReshapeVerbCatalogue.Verbs` lists one `ReshapeVerbEntry` per verb: its name, its
  measured `--help` text, and a parser taking the whole argument list and the verb's index. The
  parser gives a `VerbParseResult`: `Parsed` (with the index where the command line goes on),
  `HelpRequested` (the usage, for stdout, exit 0) or `Failed` (mlr's stderr text, exit 1). As mlr
  parses every verb before constructing any, `Construct` is a second step, and it throws
  `VerbConstructionException` with mlr's message when a regex does not compile.
- **Main flags.** `fill-empty -v` infers its value with the inference the main flags choose
  (`-S`, `-A`, `-O`), passed in through `VerbConstructionOptions.InferType`.
- **Header.** `unsparsify --from-header` and `--only-header` read the reader's header from a new
  `RecordContext.HeaderFieldNames` in `Snip.Miller.Records`, as Go reads
  `context.HeaderFieldNames`; the readers with a header line give it (`IHeaderRecordReader`, BL-845), and it holds on after them to the end of the stream.
- **Strings.** A value a verb makes from text (`nest` pieces, `reshape` keys, `unsparsify` and
  `fill-empty -S` fillers, `sec2gmt` timestamps) is a string, never inferred, as mlr's
  `mlrval.FromString` is (measured: `--ojson` quotes `"1"`). A map or array value is used as
  Miller's multi-line JSON where mlr stringifies it.
- **Sorting.** `reshape -S -n` ports facette/natsort's `Compare` and Go's `sort.SliceStable`
  step for step, since that comparison calls `1` and `01` each less than the other and only Go's
  swaps give mlr's order (pinned on 45 and 23 keys); `-S` alone sorts by code point.
- **Regexes.** Verb regexes keep Miller's `"..."`, `/.../` and trailing `i` handling and compile
  with .NET's engine; Go's RE2 syntax differs only in corners (for example `\d` matches
  non-ASCII digits here).

## Known differences

- **One field per name.** Go's records are linked lists, so `nest --explode --pairs` and
  `--implode --across-fields` can leave two fields with one name (`nest -e -p -F --nested-ps = -f x` on `x=a;b;c,y=d` gives `x=a,x=b,x=c,y=d`; here `x=c,y=d`).
  `MillerMap` holds one field per name, so the later value takes the first one's place. Changing
  that is a change to `Snip.Miller.Records` for every part, not worth one corner of one verb.
- **Go's panics.** `sec2gmt ''` makes mlr panic (exit 2, a Go stack trace); here the empty
  argument is the (empty) field list. `"i` and `/i` as a regex panic in Go; here they compile as
  given.
- **Extreme times.** `sec2gmt` on a value past what a 64-bit nanosecond or second count holds
  follows Go's overflowing float-to-int conversion in mlr; here the calendar is computed without
  that overflow (the same limit as ADR-0095).

## Consequences

BL-176 enumerates the catalogue, maps `HelpRequested` to exit 0 and `Failed` or a
`VerbConstructionException` to exit 1, and fills `HeaderFieldNames` and `InferType` from the readers
and the main flags.
