---
id: BL-067
title: Add differential tests of snip search against ripgrep 16.0.0
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-066]
touches: [Conformance/Ripgrep, Snip.slnx, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-17
completed:
---
# BL-067 — Add differential tests of snip search against ripgrep 16.0.0

## Goal

Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests runs snip search and rg 16.0.0 on the same fixtures and compares exit code, stdout and stderr byte for byte.

## Context

The harness already finds rg through SNIP_UPSTREAM_RIPGREP (Set-DifferentialEnvironment.ps1). Model the project on Conformance/Fd. rg searches files in parallel, so pass -j1 or --sort path in cases with several files. A difference kept on purpose is one line in KnownDifferences.txt.

## Acceptance criteria

- [ ] Snip.Conformance.Ripgrep.IntegrationTests is in Snip.slnx and holds a differential case for each row of the measured-behaviour and error tables in Documentation/Product/Upstreams/Ripgrep.md, each passing against rg 16.0.0 or listed in KnownDifferences.txt.
- [ ] Cases whose output depends on the platform (path separator, OS error text) are pinned per platform or listed in KnownDifferences.txt.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 3436cca0 5586b177.
