---
id: BL-221
title: Wire snip json: JqCommand composes the jq parts
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-211, BL-215, BL-216, BL-217, BL-218, BL-219, BL-220]
touches: [Original/Jq/Snip.Jq.UnitLibrary, Original/Jq/Snip.Jq.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-221 — Wire snip json: JqCommand composes the jq parts

## Goal

snip json behaves as jq-1.8.2: JqCommand parses options, compiles the program, registers every Builtins library, reads files or standard input, writes the outputs and returns jq's exit codes (0, 1 and 4 for -e, 2, 3, 5 and halt_error codes).

## Context

Filed by BL-026. Replace NotYetPorted.Report in JqCommand.cs. Exit codes and messages in Jq.md (`Could not open file missing.json: No such file or directory`, exit 2). Keep snip --ai-help right for snip json. Add the attribution in Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md wherever Snip ships notices. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081.

## Acceptance criteria

- [ ] Each exit code in Jq.md has a unit test through JqCommand.
- [ ] snip --ai-help describes snip json and its options.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: ceb88cc1 5e5f3951 f7529e65.
