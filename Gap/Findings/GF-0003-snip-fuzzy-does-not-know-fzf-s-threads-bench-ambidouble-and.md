---
id: GF-0003
title: snip fuzzy does not know fzf's --threads, --bench, --ambidouble and --no-tty-default
area: options
platform: linux
key: options:fzf:unknown-matcher-and-terminal-options
severity: High
status: open
scope: target
introduced-in:
opened: 2027-01-01_0049
closed:
regression: false
items: [options:fzf:--ambidouble, options:fzf:--bench, options:fzf:--no-tty-default, options:fzf:--threads]
touches: [Snip.Fzf.Options.UnitLibrary, Snip.Fzf.Options.UnitTests, Snip.Fzf.Filter.UnitLibrary, Snip.Fzf.Filter.UnitTests, Snip.Fzf.Render.UnitLibrary, Snip.Fzf.Render.UnitTests, Snip.Fzf.Terminal.UnitLibrary, Snip.Fzf.Terminal.UnitTests, Snip.Fzf.UnitLibrary, Snip.Fzf.UnitTests]
task:
tasks: []
---
# GF-0003 - snip fuzzy does not know fzf's --threads, --bench, --ambidouble and --no-tty-default

## Summary

Snip differs from its pinned upstream in options on linux: snip fuzzy does not know fzf's --threads, --bench, --ambidouble and --no-tty-default.

## Evidence

Expected 'docs: a known option' (man/man1/fzf.1 defines all four, and src/options.go parses them). Actual: exit 2, 'unknown option: --ambidouble', and the same for --bench, --no-tty-default and --threads. Reproduce on linux: snip fuzzy --threads ; snip fuzzy --bench ; snip fuzzy --ambidouble ; snip fuzzy --no-tty-default.

## Suggestion

Register the four in FzfOptionTable (Snip.Fzf.Options.UnitLibrary), following fzf 0.76.0's src/options.go and man page. --threads=N takes an integer ('number of threads required'; a negative one gives '--threads must be a positive integer') and sets the number of matcher threads. --bench=DURATION ('duration required (e.g. 3s, 500ms)', 'invalid duration for --bench: X') runs --filter repeatedly for that long and prints timing statistics. --ambidouble, with --no-ambidouble, counts ambiguous-width characters as two columns. --no-tty-default finds the TTY through standard error instead of /dev/tty; check how --tty-default is handled at the same time. Measure the real binary before pinning any output. Keep --ai-help right for the options this changes (CLAUDE.md).

## Measurements

- 2027-01-01_0049: 4 of 4 items are gaps.
- 2027-01-01_0119: 4 of 4 items are gaps.

## Log

- 2027-01-01_0049: Opened by gap-options.
