---
id: BL-1029
title: Port snip diff: two files in the normal and unified formats
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-1028]
touches: [Original/Diff, CommandLine/Composition, CommandLine/Cli, Hosts, Conformance/Diff, Conformance/Harness, Snip.slnx, Directory.Build.props, CLAUDE.md, DarkFactory/LaneRules.md, Documentation, README.md, llms.txt, DOWNLOAD.md, .github/site/download/index.html.template]
requirement: none
created: 2026-12-30
completed: 2026-12-30
---
# BL-1029 — Port snip diff: two files in the normal and unified formats

## Goal

`snip diff OLD NEW` and `snip diff -u OLD NEW` give GNU diff's bytes and exit codes through the console, the API and the MCP server.

## Context

Snippy's request of 2026-12-30, approved by Stewart. See the ADR of BL-1028 for the oracle and the licence rule: never read
diffutils' source. Follow the `port` pipeline and `new-project`. The command only reads.

## Acceptance criteria

- [x] Differential tests against the pinned `diff` match stdout, stderr and exit code (0 same, 1 differ, 2 trouble) for the normal and `-u` formats, including changes that can be shown in more than one way.
- [x] `snip diff` is registered and reached by the console, `Snip.Api` and `Snip.Mcp`; `CLAUDE.md` lists it.
- [x] An option not yet ported ends with exit code 2 and says so.
- [x] Large and very different files end without hanging or running out of memory.
- [x] The quality gates and fast tests pass.

## Notes

- `touches` was widened while working (no other task was in Doing): pages and descriptions that counted the ten commands
  became untrue (README.md, llms.txt, DOWNLOAD.md, the download page, the wiki, DarkFactory/LaneRules.md), the known
  differences and the ADR index gained lines, and `snip --ai-help` names which commands write text only (CommandLine/Cli).
- How hunks are chosen, and how each rule was measured, is ADR-0591.
- `.github/workflows/integration.yml` was not changed, so CI does not compare `snip diff` with GNU diff: its installer
  downloads only programs Stewart has approved (ADR-0015, ADR-0590). Stewart's to decide.

## Log

- 2026-12-30: Created.
- 2026-12-30: Backlog -> Doing. Criteria at claim: 88521f66 78ce8ed6 c5b660d0 9f1ca43f 792bd323.
- 2026-12-30: Doing -> Done. snip diff ported: normal and unified formats through the console, API and MCP server; differential tests 79 of 79 and quality gates clean. CI does not install the oracle.
