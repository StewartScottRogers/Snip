---
id: BL-1029
title: Port snip diff: two files in the normal and unified formats
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-1028]
touches: [Original/Diff, CommandLine/Composition, Hosts, Conformance/Diff, Snip.slnx, Directory.Build.props, CLAUDE.md]
requirement: none
created: 2026-12-30
completed:
---
# BL-1029 — Port snip diff: two files in the normal and unified formats

## Goal

`snip diff OLD NEW` and `snip diff -u OLD NEW` give GNU diff's bytes and exit codes through the console, the API and the MCP server.

## Context

Snippy's request of 2026-12-30, approved by Stewart. See the ADR of BL-1028 for the oracle and the licence rule: never read
diffutils' source. Follow the `port` pipeline and `new-project`. The command only reads.

## Acceptance criteria

- [ ] Differential tests against the pinned `diff` match stdout, stderr and exit code (0 same, 1 differ, 2 trouble) for the normal and `-u` formats, including changes that can be shown in more than one way.
- [ ] `snip diff` is registered and reached by the console, `Snip.Api` and `Snip.Mcp`; `CLAUDE.md` lists it.
- [ ] An option not yet ported ends with exit code 2 and says so.
- [ ] Large and very different files end without hanging or running out of memory.
- [ ] The quality gates and fast tests pass.

## Notes

## Log

- 2026-12-30: Created.
- 2026-12-30: Backlog -> Doing. Criteria at claim: 88521f66 78ce8ed6 c5b660d0 9f1ca43f 792bd323.
