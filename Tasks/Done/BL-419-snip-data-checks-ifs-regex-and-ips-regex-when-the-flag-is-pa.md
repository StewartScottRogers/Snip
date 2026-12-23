---
id: BL-419
title: snip data checks --ifs-regex and --ips-regex when the flag is parsed, as mlr 6.24.0 does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-176]
touches: [Original/Miller/Snip.Miller.Options.UnitLibrary, Original/Miller/Snip.Miller.Options.UnitTests, Original/Miller/Snip.Miller.Formats.UnitLibrary/Abstractions/GoRegexSyntax.cs, Original/Miller/Snip.Miller.UnitTests/MillerCommandTests.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-419 — snip data checks --ifs-regex and --ips-regex when the flag is parsed, as mlr 6.24.0 does

## Goal

A bad --ifs-regex or --ips-regex fails with mlr's message whatever the input format.

## Context

Measured in BL-176: mlr --icsv --ifs-regex '(' cat in.csv exits 1 with 'mlr: error parsing regexp: missing closing ): `(`'. snip data reads the CSV and exits 0, because the regex is compiled only by the DKVP and NIDX readers. Go compiles the regex in the main flag table. Do the same in Snip.Miller.Options (as MillerFlagTable's other value errors are reported).

## Acceptance criteria

- [x] snip data --icsv --ifs-regex '(' cat in.csv gives mlr 6.24.0's stderr and exit 1, pinned by a unit test.
- [x] The same holds for --ips-regex, pinned by a unit test.

## Notes

- `Snip.Miller.Options` now references `Snip.Miller.Formats` and checks both regexes with `GoRegexSyntax.Check`, made public for it. Only the syntax is checked: mlr accepts `\p{Greek}`, which .NET refuses, so a CSV run with it must still succeed.
- `touches` gained `GoRegexSyntax.cs` (made public) and `MillerCommandTests.cs` (the exact command line with its exit code and stderr); no task in Doing names them.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 2265be83 12945fd4.
- 2026-12-22: Doing -> Done. A separator regex Go refuses fails with mlr's message and exit 1 whatever the input format
