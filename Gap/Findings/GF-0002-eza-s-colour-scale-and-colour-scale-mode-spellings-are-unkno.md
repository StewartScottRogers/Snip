---
id: GF-0002
title: eza's --colour-scale and --colour-scale-mode spellings are unknown to snip list
area: options
platform: linux
key: options:eza:colour-scale-aliases
severity: Medium
status: open
scope: target
introduced-in:
opened: 2027-01-01_0049
closed:
regression: false
items: [options:eza:--colour-scale, options:eza:--colour-scale-mode]
touches: [Snip.Eza.Options.UnitLibrary, Snip.Eza.Options.UnitTests]
task: BL-1046
tasks: [BL-1046]
---
# GF-0002 - eza's --colour-scale and --colour-scale-mode spellings are unknown to snip list

## Summary

Snip differs from its pinned upstream in options on linux: eza's --colour-scale and --colour-scale-mode spellings are unknown to snip list.

## Evidence

Expected 'docs: a known option' (man/eza.1.md lists '`--color-scale`, `--colour-scale`' and '`--color-scale-mode=MODE`, `--colour-scale-mode=MODE`'). Actual: exit 2, "error: unexpected argument '--colour-scale' found ... a similar argument exists: '--color-scale'", and the same for --colour-scale-mode. Reproduce on linux: snip list --colour-scale ; snip list --colour-scale-mode.

## Suggestion

In Snip.Eza.Options.UnitLibrary, add 'colour-scale' -> 'color-scale' and 'colour-scale-mode' -> 'color-scale-mode' to EzaOptionTable.HiddenAliases, which already maps 'colour' to 'color' (man/eza.1.md, the display options). Test that each spelling behaves as the 'color' one does. Keep --ai-help right for the options this changes (CLAUDE.md).

## Measurements

- 2027-01-01_0049: 2 of 2 items are gaps.
- 2027-01-01_0119: 2 of 2 items are gaps.

## Log

- 2027-01-01_0049: Opened by gap-options.
- 2027-01-01_0138: Filed BL-1046.
