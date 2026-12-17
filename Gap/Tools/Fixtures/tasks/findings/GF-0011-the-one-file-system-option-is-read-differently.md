---
id: GF-0011
title: The one-file-system option is read differently
area: options
platform: linux
key: options:fd:the-one-file-system-option-is-read-differently
severity: Medium
status: open
scope: target
introduced-in: fd v8.0.0
opened: 2026-10-15_1200
closed:
regression: false
items: [options:fd:--one-file-system]
touches: [Snip.Fd.UnitLibrary]
task:
tasks: []
---
# GF-0011 - The one-file-system option is read differently

## Summary

Fixture finding for New-TasksFromGaps.ps1's self-test: a linux finding.

## Evidence

Evidence text of GF-0011: `snip --unix-socket /tmp/s http://localhost/` exits 7 on the reference and 2 on Snip.

## Suggestion

Suggestion text of GF-0011: read the path as snip does on Linux.

## Measurements

- 2026-10-15_1200: 1 of 1 items are gaps.

## Log

- 2026-10-15_1200: Opened by gap-options.
