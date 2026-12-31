---
id: BL-1038
title: Audit snip diff by agents that built none of it, and fix or file the findings
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-1037, BL-1040, BL-1041]
touches: [Original/Diff, Conformance/Diff]
lane: no
requirement: none
created: 2026-12-31
completed:
---
# BL-1038 — Audit snip diff by agents that built none of it, and fix or file the findings

## Goal

`snip diff` is audited by agents that built none of it, and its findings are fixed or filed.

## Context

Stage 'audit' of CLAUDE.md, 'New commands go one at a time'. Interactive: the session starts fresh agents for security
(hostile files, patterns, formats and trees, in the console, API and MCP hosts), conformance against the pinned `diff`, and
truthfulness of its documents. They only report. This is not the audit office's run and writes nothing under `Audit/`.

## Acceptance criteria

- [ ] Three fresh agents (security, conformance, truthfulness) have reported, and each finding is listed in Notes with what became of it.
- [ ] Each finding that meets CLAUDE.md's rule for a task is fixed, with a test; the rest are one line in `KnownDifferences.txt`.
- [ ] CI and Integration tests pass on the commit with the fixes.

## Notes

## Log

- 2026-12-31: Created.
- 2026-12-31: Backlog -> Doing. Criteria at claim: 27680ccb 6c51bd9a 94fcf498.
- 2026-12-31: Doing -> Backlog. The three audits have reported; BL-1041 fixes the findings first.
