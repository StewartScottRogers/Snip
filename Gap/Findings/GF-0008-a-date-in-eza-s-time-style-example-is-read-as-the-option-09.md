---
id: GF-0008
title: A date in eza's time-style example is read as the option --09-30
area: options
platform: linux
key: options:eza:date-example-read-as-option
severity: Low
status: open
scope: target
introduced-in:
opened: 2027-01-01_0049
closed:
regression: false
items: [options:eza:--09-30]
touches: []
task:
tasks: []
---
# GF-0008 - A date in eza's time-style example is read as the option --09-30

## Summary

Snip differs from its pinned upstream in options on linux: A date in eza's time-style example is read as the option --09-30.

## Evidence

Expected 'docs: a known option'. Actual: exit 2, "error: unexpected argument '--09-30' found". Reproduce on linux: snip list --09-30. The only source is man/eza.1.md's two-line time format example: recent files => "`--09-30 13:34`".

## Suggestion

Change nothing in Snip. The gap office should list this key as not-an-option in its exclusions.

## Measurements

- 2027-01-01_0049: 1 of 1 items are gaps.
- 2027-01-01_0119: 1 of 1 items are gaps.

## Log

- 2027-01-01_0049: Opened by gap-options.
