---
id: BL-1031
title: Have CI download GNU diff so snip diff is compared on every run
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [.github/workflows/integration.yml, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-30
completed: 2026-12-30
---
# BL-1031 — Have CI download GNU diff so snip diff is compared on every run

## Goal

The Integration tests workflow downloads the pinned GNU diff on Linux and Windows, so `snip diff` is compared with it on every run.

## Context

Stewart approved on 2026-12-30 that CI downloads it (ADR-0015 asks their approval for each downloaded program). ADR-0590 pins the
downloads and their SHA-256: Git for Windows' MinGit and Debian's package. macOS has none.

## Acceptance criteria

- [x] `Install-PinnedUpstreams.ps1` installs `diffutils` on a Linux and a Windows runner and names it in `SNIP_UPSTREAM_DIFFUTILS`, and the workflow runs it on both.
- [x] Run on this computer, the script installs GNU diff 3.12 and the diff differential tests pass against it.
- [x] An ADR records Stewart's approval.

## Notes

## Log

- 2026-12-30: Created.
- 2026-12-30: Backlog -> Doing. Criteria at claim: ffd6f1cf 899c14b5 0df6eea3.
- 2026-12-30: Doing -> Done. CI installs the pinned GNU diff on Linux and Windows; tried on both, and the 79 diff tests pass on Windows.
