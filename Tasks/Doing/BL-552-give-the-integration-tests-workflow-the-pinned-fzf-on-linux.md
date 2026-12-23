---
id: BL-552
title: Give the Integration tests workflow the pinned fzf on Linux so its differential tests run in CI
priority: Normal
assignee: Claude
pipeline: direct
depends-on: []
touches: [.github/workflows/integration.yml]
requirement: none
created: 2026-12-22
completed:
---
# BL-552 — Give the Integration tests workflow the pinned fzf on Linux so its differential tests run in CI

## Goal

The Integration tests workflow runs the fzf differential tests against the pinned fzf 0.76.0 on Linux, so their results there are passes or failures, not Inconclusive.

## Context

`.github/workflows/integration.yml` installs no upstream and sets no `SNIP_UPSTREAM_*` variable, so every differential test ends Inconclusive in CI. BL-385, BL-386 and BL-387 each have a criterion that their pty tests are green "on Linux in CI", which nothing can meet until this is done. On the Linux job, before the Integration tests step, run `./Get-UpstreamBinaries.ps1 -Upstream fzf` and set `SNIP_UPSTREAM_FZF` through `$GITHUB_ENV`. The script trusts an asset's SHA-256 on first use (ADR-0015) and a fresh runner always is one, so give the step the expected SHA-256 to check, since the workflow's token can write to the repository. `ubuntu-latest` has util-linux's `script`. The other upstreams may follow the same way in tasks of their own, once their Linux differences are known.

## Acceptance criteria

- [ ] The Linux job of `.github/workflows/integration.yml` downloads fzf at the release in `UpstreamVersions.json`, checks its SHA-256 and sets `SNIP_UPSTREAM_FZF`; a failed download leaves the other Integration tests running.
- [ ] A finished Integration tests run on `work/dark-factory` shows `FzfDefaultScreenTests` and `PtyDriverTests` passed on Linux, with none Inconclusive; its run ID is in Notes.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 787279e1 3df3f2d2.
