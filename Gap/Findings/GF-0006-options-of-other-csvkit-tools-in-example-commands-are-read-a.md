---
id: GF-0006
title: Options of other csvkit tools in example commands are read as csvclean and csvcut options
area: options
platform: linux
key: options:csvkit:other-tools-options-in-examples
severity: Low
status: open
scope: target
introduced-in:
opened: 2027-01-01_0049
closed:
regression: false
items: [options:csvkit:csvclean:--count, options:csvkit:csvcut:--query]
touches: []
task: BL-1050
tasks: [BL-1050]
---
# GF-0006 - Options of other csvkit tools in example commands are read as csvclean and csvcut options

## Summary

Snip differs from its pinned upstream in options on linux: Options of other csvkit tools in example commands are read as csvclean and csvcut options.

## Evidence

Expected 'docs: a known option'. Actual: exit 2, 'unrecognized arguments: --count' and '--query'. Reproduce on linux: snip csv csvclean --count ; snip csv csvcut --query. The only sources are examples that pipe to another tool: docs/scripts/csvclean.rst has 'csvclean -a examples/bad.csv 2>&1 >/dev/null | csvstat --count', and docs/scripts/csvcut.rst has "csvcut -c 1 ... | csvsql --query 'SELECT ...'".

## Suggestion

Change nothing in Snip: these belong to csvstat and csvsql. The gap office should list both keys as not-an-option in its exclusions.

## Measurements

- 2027-01-01_0049: 2 of 2 items are gaps.
- 2027-01-01_0119: 2 of 2 items are gaps.

## Log

- 2027-01-01_0049: Opened by gap-options.
- 2027-01-01_0143: Filed BL-1050.
