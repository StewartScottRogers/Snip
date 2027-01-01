---
id: GF-0010
title: jq's build configuration switch --disable-decnum is read as a command-line option
area: options
platform: linux
key: options:jq:build-option-read-as-option
severity: Low
status: open
scope: target
introduced-in:
opened: 2027-01-01_0049
closed:
regression: false
items: [options:jq:--disable-decnum]
touches: []
task:
tasks: []
---
# GF-0010 - jq's build configuration switch --disable-decnum is read as a command-line option

## Summary

Snip differs from its pinned upstream in options on linux: jq's build configuration switch --disable-decnum is read as a command-line option.

## Evidence

Expected 'docs: a known option'. Actual: exit 2, 'jq: Unknown option --disable-decnum'. Reproduce on linux: snip json --disable-decnum. The manual calls it 'the `--disable-decnum` build configuration option', and jq-1.8.2's src/main.c has no such option, so jq reports it as unknown too.

## Suggestion

Change nothing in Snip. The gap office should list this key as not-an-option in its exclusions.

## Measurements

- 2027-01-01_0049: 1 of 1 items are gaps.
- 2027-01-01_0119: 1 of 1 items are gaps.

## Log

- 2027-01-01_0049: Opened by gap-options.
