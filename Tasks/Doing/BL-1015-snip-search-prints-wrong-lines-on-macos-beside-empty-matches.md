---
id: BL-1015
title: snip search prints wrong lines on macOS beside empty matches (-v with -B, -P with ^ or ^$): 11 unit tests fail
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep]
requirement: none
created: 2026-12-29
completed:
---
# BL-1015 — snip search prints wrong lines on macOS beside empty matches (-v with -B, -P with ^ or ^$): 11 unit tests fail

## Goal

snip search prints what rg prints on macOS too, beside empty matches.

## Context

Job Build and test (macos-latest): 11 of 916 tests of Snip.Ripgrep.UnitTests fail; Windows and Linux pass. Examples: -v -m2 -B1 \S drops the last line; -P -n --column ^$ prints '3:1:' for '3:'; -P --stats ^$ counts 2 matches for 1. First seen in CI run 52447703107 (commit 3c9e0ae7). The source is the same as in preview.6 (tag v0.1.0-preview.6), so preview.6 has it too: macOS CI jobs of the release commit were cancelled, and the release gate does not run these tests.

## Acceptance criteria

- [ ] - [ ] The cause of the difference on macOS is found and fixed
- [ ] The 11 tests pass in CI on macOS, Linux and Windows

## Notes

## Log

- 2026-12-29: Created.
- 2026-12-29: Backlog -> Doing. Criteria at claim: 52c72265 7ec046a9.
