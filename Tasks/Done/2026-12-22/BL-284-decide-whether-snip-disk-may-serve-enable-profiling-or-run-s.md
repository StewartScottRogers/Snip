---
id: BL-284
title: Decide whether snip disk may serve --enable-profiling or run --self-update
priority: Normal
assignee: Claude
pipeline: docs
depends-on: [BL-088]
touches: [Documentation/Planning/Decisions]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-284 — Decide whether snip disk may serve --enable-profiling or run --self-update

## Goal

Stewart decides whether gdu's --enable-profiling (pprof on localhost:6060) and --self-update (download from GitHub) may ever run in snip, and the ADR says so.

## Context

ADR-0132 keeps both refused (not yet ported, exit 2) because Snip never touches the network. A rule change is Stewart's; snip's own updates would come from its own releases, not gdu's.

## Acceptance criteria

- [x] An ADR records Stewart's decision on --enable-profiling and --self-update, and GduAiHelp says what snip disk does with each.

## Notes

- Stewart decided on 2026-12-22: "keep both refused" (ADR-0188). Only recording it was left, so the task was handed to Claude.

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Interactive session Criteria at claim: 924c8e1a.
- 2026-12-22: Doing -> Done. Kept refused (ADR-0188); the message now says it is by design.
