---
id: BL-1017
title: Snip.Api: an empty standardInput is treated as none, so a search reads the working folder
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [Hosts/Api]
requirement: none
created: 2026-12-29
completed:
---
# BL-1017 — Snip.Api: an empty standardInput is treated as none, so a search reads the working folder

## Goal

A program that gives `SnipClient.RunAsync` an empty string as standard input gets what the command line gives for empty piped input.

## Context

Reported by Snippy (message 20261229T143736Z-Snippy-to-Snip-Snip-Api-empty-standardInput-is-treated-as-none-a0d12391-12031),
seen with `Snippy.Snip.Api` 0.1.0-preview.6. `RunAsync(["search", "TODO"], "")` searches the working folder; `snip search TODO`
with empty input piped in searches that input and exits 1. Start at `Hosts/Api/Snip.Api.UnitLibrary/SnipClient.cs`. `""` is the
parameter's default, so decide what an omitted argument means as well as an empty one, and check the other commands that read
standard input. The report also says `RunAsync(args, null)` throws `ArgumentNullException`.

## Acceptance criteria

- [ ] A unit test shows `RunAsync(["search", "TODO"], "")` searching the empty input and exiting 1, with no file read.
- [ ] What omitted, empty and `null` standard input each mean is stated in the XML documentation and the README, and tested.

## Notes

## Log

- 2026-12-29: Created.
- 2026-12-29: Backlog -> Doing. Criteria at claim: b3ef4064 dbe278e5.
