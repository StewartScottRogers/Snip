---
id: BL-220
title: Port jq's command-line options into Snip.Jq.Options
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-210]
touches: [Original/Jq/Snip.Jq.Options.UnitLibrary, Original/Jq/Snip.Jq.Options.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-220 — Port jq's command-line options into Snip.Jq.Options

## Goal

Snip.Jq.Options parses jq-1.8.2's command line exactly: every option in Jq.md, short-option bundling (-abcSjMr), -Ldir, --args and --jsonargs, the filter and file operands, and its usage errors.

## Context

Filed by BL-026. Usage errors are the message and the two lines `Use jq --help for help with command-line options,` and `or see the jq manpage, or online docs at https://jqlang.org`, exit 2 (Unknown option, --indent range -1..7, --arg takes two parameters, invalid JSON text passed to --argjson, -L takes a parameter). --help text is jq's verbatim. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081.

## Acceptance criteria

- [ ] Every option in Jq.md parses, pinned by unit tests.
- [ ] Every usage error Jq.md measures renders exactly, pinned by unit tests.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Options.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 2fd8a532 b4a6b824 8c1db0cc.
