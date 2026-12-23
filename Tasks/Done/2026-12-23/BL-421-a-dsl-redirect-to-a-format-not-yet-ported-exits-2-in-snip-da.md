---
id: BL-421
title: A DSL redirect to a format not yet ported exits 2 in snip data
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-176]
touches: [Original/Miller/Snip.Miller.Dsl.Evaluator.UnitLibrary, Original/Miller/Snip.Miller.Dsl.Evaluator.UnitTests, Original/Miller/Snip.Miller.UnitLibrary/MillerRedirectRecordWriters.cs, Original/Miller/Snip.Miller.UnitTests/MillerRedirectRecordWritersTests.cs, Documentation/Planning/Decisions/ADR-0168-snip-data-answers-not-yet-ported-for-millers-unported-verbs-formats-and-flags.md]
requirement: none
created: 2026-12-18
completed: 2026-12-23
---
# BL-421 — A DSL redirect to a format not yet ported exits 2 in snip data

## Goal

put --oyaml -q 'tee > stdout, $*' answers 'snip data: the yaml format is not yet ported from Miller.' with exit 2, as other unported formats do (ADR-0168).

## Context

Found in BL-176: IDslRecordWriters.Create throws FormatException, and the evaluator prefixes it as 'mlr: ' and exits 1. So snip data prints 'mlr: snip data: the yaml format is not yet ported from Miller.' with exit 1. The seam needs a way to say 'not yet ported' (a distinct exception, or an exit code on the existing one) that the evaluator passes through unchanged.

## Acceptance criteria

- [x] snip data --icsv --ojson put --oyaml -q 'tee > stdout, $*' in.csv writes the not-yet-ported line once on stderr and exits 2, pinned by a unit test.

## Notes

- `IDslRecordWriters.Create` now throws `MillerDslException` with `ExitCode` 2 for a format not yet ported. The evaluator passes it through unchanged, from inside a DSL function too; a `FormatException` is still mlr's own error, exit 1.
- The criterion's own command, with `--oyaml`, was run on the built `snip`: exit 2, empty stdout, the line once on stderr. BL-626 is porting YAML output, so the end-to-end unit test (`MillerRedirectRecordWritersTests`) uses `--orecutils`, the format BL-627 ports last. `DslRedirectSeamTests` pins the general behaviour with a fake, whatever formats are ported.
- The format is checked at the redirect's first record, as mlr does for an unknown format, so a file it names is already created, and batches of records written before then stay written.
- `touches` widened to `MillerRedirectRecordWritersTests.cs`, which pinned the old exception, and ADR-0168, which now says when a redirect's format is answered. No other task in Doing names either.

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: c9b8e946.
- 2026-12-23: Doing -> Done. put and filter redirects to a format not yet ported write the not-yet-ported line once and exit 2
