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
completed: 2026-12-22
---
# BL-552 — Give the Integration tests workflow the pinned fzf on Linux so its differential tests run in CI

## Goal

The Integration tests workflow runs the fzf differential tests against the pinned fzf 0.76.0 on Linux, so their results there are passes or failures, not Inconclusive.

## Context

`.github/workflows/integration.yml` installs no upstream and sets no `SNIP_UPSTREAM_*` variable, so every differential test ends Inconclusive in CI. BL-385, BL-386 and BL-387 each have a criterion that their pty tests are green "on Linux in CI", which nothing can meet until this is done. On the Linux job, before the Integration tests step, run `./Get-UpstreamBinaries.ps1 -Upstream fzf` and set `SNIP_UPSTREAM_FZF` through `$GITHUB_ENV`. The script trusts an asset's SHA-256 on first use (ADR-0015) and a fresh runner always is one, so give the step the expected SHA-256 to check, since the workflow's token can write to the repository. `ubuntu-latest` has util-linux's `script`. The other upstreams may follow the same way in tasks of their own, once their Linux differences are known.

## Acceptance criteria

- [x] The Linux job of `.github/workflows/integration.yml` downloads fzf at the release in `UpstreamVersions.json`, checks its SHA-256 and sets `SNIP_UPSTREAM_FZF`; a failed download leaves the other Integration tests running.
- [x] A finished Integration tests run on `work/dark-factory` shows `FzfDefaultScreenTests` and `PtyDriverTests` passed on Linux, with none Inconclusive; its run ID is in Notes.

## Notes

- Run 51208386096 (commit 4b91242c): the Linux job installed fzf 0.76.0 and all 109 tests of `Snip.Conformance.Fzf.IntegrationTests`, which holds `FzfDefaultScreenTests` and `PtyDriverTests`, passed with none Inconclusive.
- The step records the expected SHA-256 where `Get-UpstreamBinaries.ps1` looks for a first-use hash, so the script refuses any other download. The asset name follows `UpstreamVersions.json`: a new pin needs a new hash here.
- A failed download was not provoked in CI: `continue-on-error` on the step is what keeps the other tests running, and `SNIP_UPSTREAM_FZF` is set only as its last line.

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 787279e1 3df3f2d2.
- 2026-12-22: Doing -> Done. The Linux Integration tests job runs the fzf differential tests against the pinned fzf 0.76.0: 109 passed, none Inconclusive.
