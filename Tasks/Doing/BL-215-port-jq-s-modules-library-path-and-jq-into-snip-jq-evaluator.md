---
id: BL-215
title: Port jq's modules, library path and ~/.jq into Snip.Jq.Evaluator
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-243, BL-239, BL-240, BL-241, BL-242]
touches: [Original/Jq/Snip.Jq.Evaluator.UnitLibrary/Modules, Original/Jq/Snip.Jq.Evaluator.UnitTests/Modules]
requirement: none
created: 2026-12-17
completed:
---
# BL-215 — Port jq's modules, library path and ~/.jq into Snip.Jq.Evaluator

## Goal

Snip.Jq.Evaluator resolves import and include directives, modulemeta, get_search_list, -L search paths and the ~/.jq library as jq-1.8.2 does.

## Context

Filed by BL-026. Measured: `import "x" as x; 1` gives `jq: error: module not found: x`, a blank line, `jq: 1 compile error`, exit 3; HOME/.jq holding `def hello: "hi";` makes `jq -n hello` print "hi". Measure whether JQ_LIBRARY_PATH and JQ_ORIGIN are read from the environment before relying on them. Files through the file-system seam, tests in a temporary directory. jq is MIT (Documentation/Product/Upstreams/Jq.md, BL-026): its own C source and src/builtin.jq at tag jq-1.8.2 may be read and translated; its bundled dtoa, decNumber and NetBSD strptime code is not translated (Original/Jq/Snip.Jq.UnitLibrary/CLAUDE.md). The pinned jq-1.8.2 binary decides every byte and exit code (ADR-0002): measure before pinning, and pin Windows (CR LF unless -b) and Linux/macOS (LF) answers separately. BCL only. Library layout and references: ADR-0081.

## Acceptance criteria

- [ ] import, include, import ... as $data (JSON data modules) and ~/.jq each have a unit test against measured behaviour.
- [ ] The module-not-found error renders exactly as measured, pinned by a unit test.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Jq.Evaluator.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 63ba3b45 13f55904 820b28fd.
