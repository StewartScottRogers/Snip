---
id: GF-0007
title: Options of other programs in fzf's manual examples are read as fzf options
area: options
platform: linux
key: options:fzf:other-programs-options-in-manual
severity: Low
status: open
scope: target
introduced-in:
opened: 2027-01-01_0049
closed:
regression: false
items: [options:fzf:--brief, options:fzf:--column, options:fzf:--graph, options:fzf:--line-number, options:fzf:--no-heading, options:fzf:--oneline, options:fzf:--unix-socket]
touches: []
task:
tasks: []
---
# GF-0007 - Options of other programs in fzf's manual examples are read as fzf options

## Summary

Snip differs from its pinned upstream in options on linux: Options of other programs in fzf's manual examples are read as fzf options.

## Evidence

Expected 'docs: a known option'. Actual: exit 2, 'unknown option: <option>'. Reproduce on linux: snip fuzzy --brief. In man/man1/fzf.1 each one is an argument of another program: 'file --brief {}', 'rg --column --line-number --no-heading', 'git log --oneline --graph', "git grep --line-number ''" and 'curl --unix-socket /tmp/fzf.sock'.

## Suggestion

Change nothing in Snip. The gap office should list these seven keys as not-an-option in its exclusions.

## Measurements

- 2027-01-01_0049: 7 of 7 items are gaps.
- 2027-01-01_0119: 7 of 7 items are gaps.

## Log

- 2027-01-01_0049: Opened by gap-options.
