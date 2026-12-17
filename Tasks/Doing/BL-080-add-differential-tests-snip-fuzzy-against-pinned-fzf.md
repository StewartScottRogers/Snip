---
id: BL-080
title: Add differential tests: snip fuzzy against pinned fzf
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-079]
touches: [Conformance/Fzf, Snip.slnx, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-17
completed:
---
# BL-080 — Add differential tests: snip fuzzy against pinned fzf

## Goal

Differential tests run snip fuzzy and the pinned fzf 0.76.0 on the same standard input and compare exit code, stdout and stderr byte for byte.

## Context

Model on Conformance/Fd/Snip.Conformance.Fd.IntegrationTests (BL-012) and the harness in Conformance/Harness, which already passes standard input to both processes. Create Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests with the new-project skill and one line in Snip.slnx. Cases: every row of the Filter mode and Errors tables in Documentation/Product/Upstreams/Fzf.md. Run only filter mode: without -f fzf waits for a terminal and never exits. Set FZF_DEFAULT_OPTS and FZF_DEFAULT_OPTS_FILE explicitly (empty) for both, so the developer's own settings do not leak in. Input is plain ASCII lines, so no case depends on the platform; check that before adding any case that names paths.

## Acceptance criteria

- [ ] Snip.Conformance.Fzf.IntegrationTests exists, in Snip.slnx, every test carrying TestCategory Integration.
- [ ] Each row of Fzf.md's Filter mode and Errors tables is a differential case and passes against the pinned fzf 0.76.0 (or is one line in KnownDifferences.txt with its reason).
- [ ] With no pinned binary present, the cases end Inconclusive, as the Fd cases do.
- [ ] dotnet build is clean and the fast tests are green.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 10b9780a e4ddb22c c43e016b afa6a2f6.
