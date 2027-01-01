---
id: GF-0009
title: trash-put's --trash-dir in gdu's --trash-command example is read as a gdu option
area: options
platform: linux
key: options:gdu:trash-command-example-read-as-option
severity: Low
status: open
scope: target
introduced-in:
opened: 2027-01-01_0049
closed:
regression: false
items: [options:gdu:--trash-dir]
touches: []
task:
tasks: []
---
# GF-0009 - trash-put's --trash-dir in gdu's --trash-command example is read as a gdu option

## Summary

Snip differs from its pinned upstream in options on linux: trash-put's --trash-dir in gdu's --trash-command example is read as a gdu option.

## Evidence

Expected 'docs: a known option'. Actual: exit 1, 'Error: unknown flag: --trash-dir'. Reproduce on linux: snip disk --trash-dir. gdu.1.md names it only inside --trash-command's description: 'For example: trash-put --trash-dir ~/mytrash'.

## Suggestion

Change nothing in Snip. The gap office should list this key as not-an-option in its exclusions.

## Measurements

- 2027-01-01_0049: 1 of 1 items are gaps.
- 2027-01-01_0119: 1 of 1 items are gaps.

## Log

- 2027-01-01_0049: Opened by gap-options.
