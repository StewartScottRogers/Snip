---
id: GF-0004
title: snip json answers jq's --run-tests with 'not yet ported'
area: options
platform: linux
key: options:jq:run-tests-not-ported
severity: High
status: open
scope: target
introduced-in:
opened: 2027-01-01_0049
closed:
regression: false
items: [options:jq:--run-tests]
touches: [Snip.Jq.UnitLibrary, Snip.Jq.UnitTests]
task: BL-1048
tasks: [BL-1048]
---
# GF-0004 - snip json answers jq's --run-tests with 'not yet ported'

## Summary

Snip differs from its pinned upstream in options on linux: snip json answers jq's --run-tests with 'not yet ported'.

## Evidence

Expected 'docs: a known option' (the jq manual documents '--run-tests [filename]', and src/main.c handles it). Actual: exit 2, 'snip json: --run-tests is not yet ported from jq.' Reproduce on linux: snip json --run-tests.

## Suggestion

Port jq-1.8.2's test-file runner. Snip.Jq.Options.UnitLibrary already parses --run-tests and hands over the remaining arguments, so replace the NotYetPorted answer for JqParseOutcome.RunTests in Snip.Jq.UnitLibrary's JqCommand. The manual's --run-tests entry gives the input format. Measure the real binary before pinning its report text and exit code. Update JqAiHelp, which lists it as not yet ported, and keep --ai-help right for the options this changes (CLAUDE.md).

## Measurements

- 2027-01-01_0049: 1 of 1 items are gaps.
- 2027-01-01_0119: 1 of 1 items are gaps.

## Log

- 2027-01-01_0049: Opened by gap-options.
- 2027-01-01_0143: Filed BL-1048.
