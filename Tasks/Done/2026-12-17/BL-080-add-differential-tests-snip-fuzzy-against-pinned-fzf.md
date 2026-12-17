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
completed: 2026-12-17
---
# BL-080 — Add differential tests: snip fuzzy against pinned fzf

## Goal

Differential tests run snip fuzzy and the pinned fzf 0.76.0 on the same standard input and compare exit code, stdout and stderr byte for byte.

## Context

Model on Conformance/Fd/Snip.Conformance.Fd.IntegrationTests (BL-012) and the harness in Conformance/Harness, which already passes standard input to both processes. Create Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests with the new-project skill and one line in Snip.slnx. Cases: every row of the Filter mode and Errors tables in Documentation/Product/Upstreams/Fzf.md. Run only filter mode: without -f fzf waits for a terminal and never exits. Set FZF_DEFAULT_OPTS and FZF_DEFAULT_OPTS_FILE explicitly (empty) for both, so the developer's own settings do not leak in. Input is plain ASCII lines, so no case depends on the platform; check that before adding any case that names paths.

## Acceptance criteria

- [x] Snip.Conformance.Fzf.IntegrationTests exists, in Snip.slnx, every test carrying TestCategory Integration.
- [x] Each row of Fzf.md's Filter mode and Errors tables is a differential case and passes against the pinned fzf 0.76.0 (or is one line in KnownDifferences.txt with its reason).
- [x] With no pinned binary present, the cases end Inconclusive, as the Fd cases do.
- [x] dotnet build is clean and the fast tests are green.

## Notes

- Snip.Conformance.Fzf.IntegrationTests copies the Fd conformance project: 37 cases cover every row of Fzf.md's Filter mode and Errors tables (each `a / b` row split into one case per variant, the no-effect options row one case per option). All 37 pass against fzf 0.76.0 on Windows, so no line was added to KnownDifferences.txt. With SNIP_UPSTREAM_FZF unset, every case ends Inconclusive.
- Both programs get FZF_DEFAULT_OPTS and FZF_DEFAULT_OPTS_FILE set to the empty string; the FZF_DEFAULT_OPTS=--nope row overrides the first. The tree is an empty fixture because fzf reads only standard input; the input is plain ASCII naming no real file, so no case depends on the platform.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 10b9780a e4ddb22c c43e016b afa6a2f6.
- 2026-12-17: Doing -> Done. 37 differential cases run snip fuzzy and fzf 0.76.0 on the same input and match byte for byte
