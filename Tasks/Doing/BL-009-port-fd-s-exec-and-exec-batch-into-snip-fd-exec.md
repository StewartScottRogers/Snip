---
id: BL-009
title: Port fd's --exec and --exec-batch into Snip.Fd.Exec
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-001]
touches: [Snip.Fd.Exec.UnitLibrary, Snip.Fd.Exec.UnitTests]
requirement: none
created: 2026-12-16
completed:
---
# BL-009 — Port fd's --exec and --exec-batch into Snip.Fd.Exec

## Goal

Snip.Fd.Exec runs a command per result or per batch with fd's placeholders and exit-code rules.

## Context

Behaviour: Documentation/Product/Upstreams/Fd.md (BL-001). Process launch behind an injected seam so units never start a process.

## Acceptance criteria

- [ ] Placeholders `{}`, `{/}`, `{//}`, `{.}`, `{/.}` expand as fd does.
- [ ] The combined exit code follows fd's rule; Measure-CodeQuality.ps1 passes.

## Notes

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 3db79b45 cac5adfd.
