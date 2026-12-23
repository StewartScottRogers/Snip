---
id: BL-681
title: Replace the eigensolver descended from Numerical Recipes in Snip.Miller.Verbs.Stats with our own
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Miller/Snip.Miller.Verbs.Stats.UnitLibrary/Stats2, Original/Miller/Snip.Miller.Verbs.Stats.UnitTests/Stats2, Documentation/Planning/Decisions/ADR-0276-stats2-finds-eigenvalues-with-snip-s-own-closed-form.md, Documentation/Planning/Decisions/ADR-0138-miller-stats-verbs-contract-go-math-and-known-differences.md]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-681 — Replace the eigensolver descended from Numerical Recipes in Snip.Miller.Verbs.Stats with our own

## Goal

`snip data`'s `stats2` principal-component fit and the verbs that share it use an eigensolver written by Snip, not one descended from Numerical Recipes.

## Context

Miller marks its Jacobi eigensolver "Loosely adapted from Numerical Recipes" (`pkg/lib/mlrmath.go`), whose code is not under an open licence, and `BivariateMath` in `Snip.Miller.Verbs.Stats` ports it (BL-614). Stewart decided on 2026-12-23 to replace it (BL-642). The matrix is always a 2x2 real symmetric one, so write the solver from the mathematics (a closed form, or one textbook rotation) without opening the eigensolver in `BivariateMath.cs` or in Miller's source while writing it. Keep mlr's order (dominant first), its choice of sign and its answers for a diagonal, zero or non-finite matrix, all measured with the pinned mlr 6.24.0. Last digits may differ from mlr's: match where the mathematics allows, and list what cannot match in `KnownDifferences.txt`. Check whether anything else in Snip descends from Numerical Recipes, and file what is found.

## Acceptance criteria

- [x] The eigensolver ported from Miller is gone, and an ADR says how the new one was written and from what.
- [x] Unit tests pin the eigenvalues and eigenvectors of ordinary, diagonal, zero, repeated-eigenvalue, very large, very small and non-finite matrices.
- [x] The Miller differential tests for `stats2` and `merge-fields` pass, or each differing digit is listed in `KnownDifferences.txt` with its size.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for Snip.Miller.Verbs.Stats.UnitLibrary.

## Notes

- `touches` widened by ADR-0276 (new) and ADR-0138, where this library's known differences are listed.
- The solver is `SymmetricMatrixEigensolver`, written without opening the old one, Miller's or Numerical Recipes. ADR-0276 has the measurements: 6,725 generated groups, 3,077 the same bytes, 3,100 differing in last digits, 548 that mlr refuses and snip answers.
- Miller's differential tests run `stats2` without `linreg-pca`; the unit tests pin mlr's measured text for it.
- Nothing else in Snip was found to come from Numerical Recipes, so no task was filed for it. `invqnorm` is a plain Newton iteration, and Miller's `mlrmath.go` credits the book for the eigensolver only.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 2e745287 bbb5bcfd 03608a6f a80d4420.
- 2026-12-23: Doing -> Done. stats2 linreg-pca finds eigenvalues with Snip's own closed form; mlr's order and signs kept, last digits listed in KnownDifferences.txt (ADR-0276)
