---
id: GF-0005
title: Common csvkit arguments are counted against tools that refuse them upstream
area: options
platform: linux
key: options:csvkit:common-arguments-the-tool-overrides
severity: Low
status: open
scope: target
introduced-in:
opened: 2027-01-01_0049
closed:
regression: false
items: [options:csvkit:csvclean:--blanks, options:csvkit:csvclean:--date-format, options:csvkit:csvclean:--datetime-format, options:csvkit:csvclean:--locale, options:csvkit:csvclean:--no-inference, options:csvkit:csvclean:--no-leading-zeroes, options:csvkit:csvclean:--null-value, options:csvkit:csvclean:--snifflimit, options:csvkit:csvcut:--blanks, options:csvkit:csvcut:--date-format, options:csvkit:csvcut:--datetime-format, options:csvkit:csvcut:--locale, options:csvkit:csvcut:--no-inference, options:csvkit:csvcut:--no-leading-zeroes, options:csvkit:csvcut:--null-value, options:csvkit:csvcut:--snifflimit, options:csvkit:csvformat:--blanks, options:csvkit:csvformat:--date-format, options:csvkit:csvformat:--datetime-format, options:csvkit:csvformat:--no-inference, options:csvkit:csvformat:--no-leading-zeroes, options:csvkit:csvformat:--null-value, options:csvkit:csvformat:--snifflimit, options:csvkit:csvgrep:--blanks, options:csvkit:csvgrep:--date-format, options:csvkit:csvgrep:--datetime-format, options:csvkit:csvgrep:--locale, options:csvkit:csvgrep:--no-inference, options:csvkit:csvgrep:--no-leading-zeroes, options:csvkit:csvgrep:--null-value, options:csvkit:csvgrep:--snifflimit, options:csvkit:csvstack:--blanks, options:csvkit:csvstack:--date-format, options:csvkit:csvstack:--datetime-format, options:csvkit:csvstack:--locale, options:csvkit:csvstack:--no-inference, options:csvkit:csvstack:--no-leading-zeroes, options:csvkit:csvstack:--null-value, options:csvkit:csvstack:--snifflimit]
touches: []
task: BL-1049
tasks: [BL-1049]
---
# GF-0005 - Common csvkit arguments are counted against tools that refuse them upstream

## Summary

Snip differs from its pinned upstream in options on linux: Common csvkit arguments are counted against tools that refuse them upstream.

## Evidence

Expected 'docs: a known option'. Actual: exit 2, '<tool>: error: unrecognized arguments: <option>'. Reproduce on linux: snip csv csvclean --blanks. csvkit 2.2.0 answers the same way by its source. csvclean, csvcut, csvgrep and csvstack set override_flags to include 'L' and 'I', and csvformat includes 'I'. In csvkit/cli.py, 'I' removes --no-inference, --blanks, --null-value, --date-format, --datetime-format and --no-leading-zeroes, and 'L' removes --locale. --snifflimit is defined only in csvjoin, csvjson, csvlook, csvpy, csvsort, csvsql, csvstat and in2csv. docs/common_arguments.rst says 'Not every argument is supported by every tool'.

## Suggestion

Change nothing in Snip: refusing these matches csvkit 2.2.0, and Snip's tool tests already assert some of these refusals. The gap office should list these 39 keys as not-an-option in its exclusions, or build each csvkit tool's inventory from the arguments that tool accepts.

## Measurements

- 2027-01-01_0049: 39 of 39 items are gaps.
- 2027-01-01_0119: 39 of 39 items are gaps.

## Log

- 2027-01-01_0049: Opened by gap-options.
- 2027-01-01_0143: Filed BL-1049.
