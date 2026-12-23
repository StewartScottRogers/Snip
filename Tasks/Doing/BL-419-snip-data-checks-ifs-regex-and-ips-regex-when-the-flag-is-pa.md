---
id: BL-419
title: snip data checks --ifs-regex and --ips-regex when the flag is parsed, as mlr 6.24.0 does
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-176]
touches: [Original/Miller/Snip.Miller.Options.UnitLibrary, Original/Miller/Snip.Miller.Options.UnitTests]
requirement: none
created: 2026-12-18
completed:
---
# BL-419 — snip data checks --ifs-regex and --ips-regex when the flag is parsed, as mlr 6.24.0 does

## Goal

A bad --ifs-regex or --ips-regex fails with mlr's message whatever the input format.

## Context

Measured in BL-176: mlr --icsv --ifs-regex '(' cat in.csv exits 1 with 'mlr: error parsing regexp: missing closing ): `(`'. snip data reads the CSV and exits 0, because the regex is compiled only by the DKVP and NIDX readers. Go compiles the regex in the main flag table. Do the same in Snip.Miller.Options (as MillerFlagTable's other value errors are reported).

## Acceptance criteria

- [ ] snip data --icsv --ifs-regex '(' cat in.csv gives mlr 6.24.0's stderr and exit 1, pinned by a unit test.
- [ ] The same holds for --ips-regex, pinned by a unit test.

## Notes

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 2265be83 12945fd4.
