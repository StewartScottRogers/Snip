---
id: BL-707
title: Report snip data's command-line errors as JSON with --errors-json and MLR_ERRORS_JSON
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-426, BL-706]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerUnportedOptions.cs, Original/Miller/Snip.Miller.UnitTests/MillerUnportedOptionsTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerStructuredError.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/VerbWiring/MillerVerbAnswer.cs, Original/Miller/Snip.Miller.Options.UnitLibrary, Original/Miller/Snip.Miller.Options.UnitTests, Original/Miller/Snip.Miller.UnitTests/MillerStructuredErrorTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerErrorsJsonDifferentialTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerVerbOptionNames.cs, Documentation/Planning/Decisions/ADR-0530-snip-data-s-json-errors-follow-mlr-s-message-by-message-from-the-text-snip-already-writes.md, Documentation/Planning/Decisions/README.md, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-23
completed: 2026-12-27
---
# BL-707 — Report snip data's command-line errors as JSON with --errors-json and MLR_ERRORS_JSON

## Goal

With `--errors-json`, or `MLR_ERRORS_JSON` set, `snip data` reports a command-line error as mlr 6.24.0's JSON object on standard error.

## Context

Planned in BL-426. Low priority: the plain message and the exit code are already right. Today the flag answers not yet ported only when the command line is good; `snip data --errors-json nosuch` prints the plain message.

Measured with mlr 6.24.0, exit 1 each time:

- `--errors-json --icvs cat in.csv` prints, indented by two spaces: `error` (the plain message), `kind` `unknown-flag`, `token` `--icvs`, `hint` `Run 'mlr --help' for a list of main flags.`, `did_you_mean` `["--icsv","--ifs","--ips"]`. Empty members are left out.
- Kinds: `unknown-verb`, `unknown-flag`, `verb-option-error` (with `verb`), `dsl-parse-error` and `generic` (no hint).
- `head -x 3` prints the verb's usage first, then the object with `did_you_mean` `["-g","-n"]`. `cat --foo` has none.
- `put '$x='` prints `mlr: cannot parse DSL expression.` as text, then the object with `error` `parse error: unexpected EOF ("")`. A wrong argument count (`strlen(1,2)`) is `generic`. An unknown function (`nosuchf(1)`) stays plain text.
- Errors while records run stay plain text: a missing input file, a CSV `--ifs` of two characters.
- `--ofmt %s%s` is `generic`, after the plain line on stdout. A bad `--tz` is `generic`.
- `<`, `>` and `&` are written `\u003c`, `\u003e` and `\u0026`; `é` is left as it is.
- `MLR_ERRORS_JSON` counts for `1`, `true`, `True`, `TRUE`, `yes`, `Yes` and `YES`, the values `CommandRefusingProcesses.IsAskedForBy` knows; `on` does not. The flag counts anywhere on the command line, after a bad flag too.

The rules are in `pkg/climain/errors_json.go` (BSD-2-Clause): at most three near matches by edit distance, within 1 for a token up to 3 characters, 2 up to 6 and 3 beyond, sorted by distance and then name. Main flag names come from `MillerFlagTable`. For a verb's own flags mlr has a table that snip lacks; read each verb's flags from its usage text, or add the table here.

## Acceptance criteria

- [x] `MillerErrorsJsonDifferentialTests` compares every case above with mlr byte for byte.
- [x] A unit test pins the near matches for a wrong option of every ported verb that has options.
- [x] `--errors-json` is gone from `MillerUnportedOptions`, and `snip --ai-help` names it and the variable as working.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

- `touches` widened: the verb flag table is a file of its own, the decision is ADR-0530, and one difference is noted in `KnownDifferences.txt`.
- The verb flags come from `mlr help --as-json`, mlr's own catalogue, rather than from snip's usage texts.
- Compared with mlr in about 1,500 generated command lines besides the tests. What differs is mlr's panics, and the order noted in `KnownDifferences.txt`.
## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to work more deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 78df4d8a 9303daed f682f8c4 45a3a303.
- 2026-12-27: Doing -> Done. --errors-json and MLR_ERRORS_JSON write command-line errors as mlr 6.24.0's JSON; 55 differential cases match and the quality gates pass.
