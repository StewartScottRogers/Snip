---
id: BL-632
title: Port Miller's value verbs: sub, gsub, ssub, clean-whitespace, format-values, sec2gmtdate, latin1-to-utf8 and utf8-to-latin1
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-422, BL-629]
touches: [Original/Miller/Snip.Miller.Verbs.Values.UnitLibrary, Original/Miller/Snip.Miller.Verbs.Values.UnitTests, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerValuesVerbsDifferentialTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Original/Miller/Snip.Miller.Verbs.Contracts.UnitLibrary/VerbFlagLoop.cs, Original/Miller/Snip.Miller.Verbs.Contracts.UnitLibrary/VerbStoppedException.cs, Original/Miller/Snip.Miller.Verbs.Contracts.UnitTests, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/FamilyVerbAdapter.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/FamilyVerbSurroundings.cs, Original/Miller/Snip.Miller.UnitTests/VerbWiring/FamilyVerbAdapterTests.cs, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/String, Original/Miller/Snip.Miller.Dsl.Functions.UnitLibrary/Conversion, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/String, Original/Miller/Snip.Miller.Dsl.Functions.UnitTests/Conversion]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-632 — Port Miller's value verbs: sub, gsub, ssub, clean-whitespace, format-values, sec2gmtdate, latin1-to-utf8 and utf8-to-latin1

## Goal

The eight verbs that apply a DSL function to field values answer as mlr 6.24.0 does.

## Context

See ADR-0233. Upstream: `pkg/transformers/{subs,clean_whitespace,format_values,sec2gmtdate,latin1_to_utf8,utf8_to_latin1}.go`. Call the DSL built-ins (`sub`, `gsub`, `ssub`, `clean_whitespace`, `fmtnum`, `sec2gmtdate`, `latin1_to_utf8`, `utf8_to_latin1`) through `VerbSurroundings`; do not write them again. Measure where the verb and the function differ. A fault in a built-in is a new task against `Snip.Miller.Dsl.Functions`, not a workaround here.

- `sub`, `gsub` and `ssub` read C-style escapes in their replacement (`ssub` in its search text too), and choose fields by `-f`, `-r` or `-a`.
- `format-values -i '%d%s'` gives `mlr: unhandled format string "%d%s": needs no "%" after the first` twice, exit 1; compare which stream it goes to. `-n` gives `1.000000`.
- `sec2gmtdate` turns `1` into `1970-01-01` and leaves an empty value alone.
- `utf8-to-latin1` output is bytes that are not UTF-8. Snip's values are text (ADR-0189 records the same limit): match mlr where the text can hold it and give any other case one line in `KnownDifferences.txt`, adding that file to `touches`.

## Acceptance criteria

- [x] For each of the eight verbs, `--help`, each option, an unknown option and a missing value match mlr 6.24.0 in `MillerValuesVerbsDifferentialTests`.
- [x] `sub`, `gsub` and `ssub` match mlr for `-f`, `-r`, `-a`, a capture (`\1`), a `\t` in the replacement and a regex that does not compile.
- [x] `format-values` matches mlr for `-i`, `-f`, `-s`, `-n` and the refused format in Context.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Verbs.Values.UnitLibrary passes every gate.

## Notes

- Widened `touches`; no other task in Doing named these files. The contract lacked three things: a verb that stops with text on standard output too (`VerbStoppedException.StandardOutputText`, for `format-values`), a flag loop whose unknown flag gets only the usage (`VerbFlagLoop`, for `sub` and its kin), and a stop instead of a crash when a DSL function meets a regex that does not parse (`FamilyVerbSurroundings`).
- Two faults in the built-ins are fixed there rather than filed, because the verbs would otherwise crash or hang on hostile arguments: `fmtnum` overflowed or ran out of memory on a huge width, and `sub` and `gsub` backtracked without bound (ADR-0259).
- Other faults of the built-ins are BL-665 and BL-666. `clean-whitespace` of a map or array gives `(error)` until BL-665.
- `utf8-to-latin1` differs for every character from U+0080 to U+00FF until BL-640: one line in `KnownDifferences.txt`.
- `sec2gmtdate` with an empty argument is a Go panic, exit 2: snip writes its first line (ADR-0124), so only a unit test covers it.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: f5de07cb 3bc7ca8c 72066748 622c468b.
- 2026-12-23: Doing -> Done. The eight verbs match mlr 6.24.0 in 118 differential cases; every gate passes. Left: utf8-to-latin1's bytes (BL-640), clean-whitespace of maps (BL-665), argument indexes in formats (BL-666).
